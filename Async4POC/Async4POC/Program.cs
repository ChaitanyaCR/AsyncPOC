// Protobuf Streaming Pipeline - Fixed writer buffer & flush issues

using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Google.Protobuf;

public static class ProtobufStreamingPipeline
{
    private const int ChannelCapacity = 50_000;
    private const int ReaderBufferSize = 16 * 1024 * 1024;   // 16 MB
    private const int WriterBatchSize = 10_000;
    private const int ProcessorBatchSize = 1_000;

    public static async Task RunAsync(string inputFile, string outputFile, CancellationToken ct)
    {
        var readToProcess = Channel.CreateBounded<IMessage>(new BoundedChannelOptions(ChannelCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait
        });

        var processToWrite = Channel.CreateBounded<IMessage>(new BoundedChannelOptions(ChannelCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait
        });

        // Start reader
        var readerTask = ReaderAsync(inputFile, readToProcess.Writer, ct);

        // Start parallel processors
        int workerCount = Environment.ProcessorCount;
        var processorTasks = Enumerable.Range(0, workerCount)
            .Select(_ => ProcessorAsync(readToProcess.Reader, processToWrite.Writer, ct))
            .ToArray();

        // Start writer
        var writerTask = WriterAsync(outputFile, processToWrite.Reader, ct);

        // Wait for reader to finish, then processors, then signal writer completion, then wait for writer
        await readerTask.ConfigureAwait(false);
        await Task.WhenAll(processorTasks).ConfigureAwait(false);

        // All processors finished producing — complete the writer side so writer can finish.
        processToWrite.Writer.Complete();

        await writerTask.ConfigureAwait(false);
    }

    private static async Task ReaderAsync(string filePath, ChannelWriter<IMessage> writer, CancellationToken ct)
    {
        await using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, ReaderBufferSize, FileOptions.Asynchronous);
        using var codedInput = new CodedInputStream(fs, leaveOpen: true);

        try
        {
            while (!codedInput.IsAtEnd && !ct.IsCancellationRequested)
            {
                int length = codedInput.ReadLength();
                var message = new Account(); // Replace with your actual protobuf type
                codedInput.ReadMessage(message);

                await writer.WriteAsync(message, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            writer.Complete();
        }
    }

    private static async Task ProcessorAsync(ChannelReader<IMessage> reader, ChannelWriter<IMessage> writer, CancellationToken ct)
    {
        var batch = new List<IMessage>(ProcessorBatchSize);

        await foreach (var message in reader.ReadAllAsync(ct))
        {
            batch.Add(message);
            if (batch.Count >= ProcessorBatchSize)
            {
                ProcessBatch(batch);
                foreach (var processed in batch)
                    await writer.WriteAsync(processed, ct).ConfigureAwait(false);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            ProcessBatch(batch);
            foreach (var processed in batch)
                await writer.WriteAsync(processed, ct).ConfigureAwait(false);
        }
    }

    private static void ProcessBatch(List<IMessage> batch)
    {
        // Put your CPU-heavy processing here. Mutate messages in-place when possible
        foreach (var msg in batch)
        {
            // Example: (no-op)
        }
    }

    private static async Task WriterAsync(string filePath, ChannelReader<IMessage> reader, CancellationToken ct)
    {
        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, ReaderBufferSize, FileOptions.Asynchronous);

        var batch = new List<IMessage>(WriterBatchSize);

        await foreach (var message in reader.ReadAllAsync(ct))
        {
            batch.Add(message);
            if (batch.Count >= WriterBatchSize)
            {
                await FlushBatchAsync(batch, fs, ct).ConfigureAwait(false);
            }
        }

        if (batch.Count > 0)
        {
            await FlushBatchAsync(batch, fs, ct).ConfigureAwait(false);
        }

        // CodedOutputStream does not have FlushAsync — use FileStream.FlushAsync
        await fs.FlushAsync(ct).ConfigureAwait(false);
    }

    private static async Task FlushBatchAsync(List<IMessage> batch, FileStream fs, CancellationToken ct)
    {
        // Compute total bytes required for the batch (length-prefix + payload each)
        int totalSize = 0;
        var sizes = new int[batch.Count];
        for (int i = 0; i < batch.Count; i++)
        {
            int s = batch[i].CalculateSize();
            sizes[i] = s;
            totalSize += CodedOutputStream.ComputeLengthSize(s) + s;
        }

        // Rent a pooled buffer that's large enough
        byte[] buffer = ArrayPool<byte>.Shared.Rent(totalSize);
        try
        {
            // Write all messages into the rented buffer using a CodedOutputStream over the array
            var cos = new CodedOutputStream(buffer, 0, totalSize);
            for (int i = 0; i < batch.Count; i++)
            {
                int s = sizes[i];
                cos.WriteLength(s);
                batch[i].WriteTo(cos);
            }
            cos.CheckNoSpaceLeft();

            // Write the full buffer to the FileStream in one async call (no MemoryStream/CopyTo)
            await fs.WriteAsync(buffer.AsMemory(0, totalSize), ct).ConfigureAwait(false);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
            batch.Clear();
        }
    }
}
