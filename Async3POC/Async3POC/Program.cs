using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Google.Protobuf;
using ProtobufProcessor.Contracts;

namespace ProtobufProcessor
{
    class Program
    {
        private const int BufferSize = 8192;
        private static readonly int MaxConcurrency = Environment.ProcessorCount;
        private const int BatchSize = 1000; // Process in batches
        private const int ChannelCapacity = 100; // Limit in-memory items

        static async Task Main(string[] args)
        {
            args = ["/home/chaitanya/Tests/input.cf", "/home/chaitanya/Tests/output.cf"];

            if (args.Length != 2)
            {
                Console.WriteLine("Usage: ProtobufProcessor <input_file> <output_file>");
                return;
            }

            var inputFile = args[0];
            var outputFile = args[1];

            Generate.GenerateAccountFileAsync2(inputFile, 1_00_000).Wait();

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                await ProcessFileStreamingAsync(inputFile, outputFile);
                Console.WriteLine($"Processing completed in {stopwatch.ElapsedMilliseconds}ms");

                // Force garbage collection to see actual memory usage
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Console.WriteLine($"Memory usage: {GC.GetTotalMemory(true) / 1024 / 1024} MB");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }

        static async Task ProcessFileStreamingAsync(string inputFile, string outputFile)
        {
            // Use channels for bounded memory usage
            var readerToProcessorChannel = Channel.CreateBounded<(int Order, InputRecord Record)>(
                ChannelCapacity
            );
            var processorToWriterChannel = Channel.CreateBounded<(int Order, OutputRecord Record)>(
                ChannelCapacity
            );

            using var inputStream = new FileStream(
                inputFile,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                BufferSize
            );
            using var outputStream = new FileStream(
                outputFile,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                BufferSize
            );

            // Create three pipeline stages
            var readerTask = ReadRecordsAsync(inputStream, readerToProcessorChannel.Writer);
            var processorTask = ProcessRecordsAsync(
                readerToProcessorChannel.Reader,
                processorToWriterChannel.Writer
            );
            var writerTask = WriteRecordsAsync(outputStream, processorToWriterChannel.Reader);

            // Wait for all stages to complete
            await Task.WhenAll(readerTask, processorTask, writerTask);
        }

        static async Task ReadRecordsAsync(
            Stream inputStream,
            ChannelWriter<(int Order, InputRecord Record)> writer
        )
        {
            int recordOrder = 0;

            try
            {
                while (inputStream.Position < inputStream.Length)
                {
                    var record = await ReadNextRecordAsync(inputStream);
                    if (record == null)
                        break;

                    await writer.WriteAsync((recordOrder++, record));

                    // Progress reporting every 100K records
                    if (recordOrder % 100000 == 0)
                    {
                        Console.WriteLine($"Read {recordOrder:N0} records...");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading records: {ex.Message}");
            }
            finally
            {
                writer.Complete();
            }
        }

        static async Task ProcessRecordsAsync(
            ChannelReader<(int Order, InputRecord Record)> reader,
            ChannelWriter<(int Order, OutputRecord Record)> writer
        )
        {
            var semaphore = new SemaphoreSlim(MaxConcurrency);
            var activeTasks = new List<Task>();

            try
            {
                await foreach (var (order, inputRecord) in reader.ReadAllAsync())
                {
                    // Limit concurrent tasks to prevent memory explosion
                    if (activeTasks.Count >= MaxConcurrency * 2)
                    {
                        var completed = await Task.WhenAny(activeTasks);
                        activeTasks.Remove(completed);
                    }

                    var task = ProcessSingleRecordAsync(inputRecord, order, writer, semaphore);
                    activeTasks.Add(task);
                }

                // Wait for remaining tasks
                await Task.WhenAll(activeTasks);
            }
            finally
            {
                writer.Complete();
            }
        }

        static async Task ProcessSingleRecordAsync(
            InputRecord inputRecord,
            int order,
            ChannelWriter<(int Order, OutputRecord Record)> writer,
            SemaphoreSlim semaphore
        )
        {
            await semaphore.WaitAsync();

            try
            {
                var outputRecord = await ProcessBusinessLogicAsync(inputRecord);
                await writer.WriteAsync((order, outputRecord));
            }
            finally
            {
                semaphore.Release();
            }
        }

        static async Task WriteRecordsAsync(
            Stream outputStream,
            ChannelReader<(int Order, OutputRecord Record)> reader
        )
        {
            // Use a small buffer to maintain order without storing all records
            var recordBuffer = new SortedDictionary<int, OutputRecord>();
            int nextExpectedOrder = 0;
            int processedCount = 0;

            await foreach (var (order, record) in reader.ReadAllAsync())
            {
                recordBuffer[order] = record;

                // Write records in order as they become available
                while (recordBuffer.ContainsKey(nextExpectedOrder))
                {
                    var recordToWrite = recordBuffer[nextExpectedOrder];
                    recordBuffer.Remove(nextExpectedOrder);

                    await WriteRecordAsync(outputStream, recordToWrite);

                    nextExpectedOrder++;
                    processedCount++;

                    // Progress reporting
                    if (processedCount % 100000 == 0)
                    {
                        Console.WriteLine($"Written {processedCount:N0} records...");
                    }
                }
            }

            // Write any remaining records
            foreach (var kvp in recordBuffer)
            {
                await WriteRecordAsync(outputStream, kvp.Value);
            }

            await outputStream.FlushAsync();
        }

        static async Task WriteRecordAsync(Stream outputStream, OutputRecord record)
        {
            var messageBytes = record.ToByteArray();
            await WriteVarintAsync(outputStream, (uint)messageBytes.Length);
            await outputStream.WriteAsync(messageBytes);
        }

        static async Task<InputRecord?> ReadNextRecordAsync(Stream stream)
        {
            try
            {
                // Read the length prefix (varint)
                uint messageLength = await ReadVarintAsync(stream);
                if (messageLength == 0)
                    return null;

                // Read the actual message
                var messageBuffer = ArrayPool<byte>.Shared.Rent((int)messageLength);
                try
                {
                    int totalRead = 0;
                    while (totalRead < messageLength)
                    {
                        int bytesRead = await stream.ReadAsync(
                            messageBuffer,
                            totalRead,
                            (int)messageLength - totalRead
                        );
                        if (bytesRead == 0)
                            throw new EndOfStreamException();
                        totalRead += bytesRead;
                    }

                    return InputRecord.Parser.ParseFrom(messageBuffer, 0, (int)messageLength);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(messageBuffer);
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        static async Task<uint> ReadVarintAsync(Stream stream)
        {
            uint result = 0;
            int shift = 0;
            var buffer = new byte[1];

            while (shift < 32)
            {
                if (await stream.ReadAsync(buffer, 0, 1) == 0)
                    return 0; // End of stream

                byte b = buffer[0];
                result |= (uint)(b & 0x7F) << shift;

                if ((b & 0x80) == 0)
                    break;

                shift += 7;
            }

            return result;
        }

        public static async Task WriteVarintAsync(Stream stream, uint value)
        {
            var buffer = ArrayPool<byte>.Shared.Rent(10);
            try
            {
                int position = 0;
                while (value >= 0x80)
                {
                    buffer[position++] = (byte)(value | 0x80);
                    value >>= 7;
                }
                buffer[position++] = (byte)value;

                await stream.WriteAsync(buffer, 0, position);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        static async Task<OutputRecord> ProcessBusinessLogicAsync(InputRecord input)
        {
            // Your actual processing logic here
            await Task.Yield(); // Minimal async operation

            return new OutputRecord
            {
                Id = input.Id,
                ProcessedName = input.Name.ToUpperInvariant(),
                ProcessedValue = input.Value * 2.0,
                TagCount = input.Tags.Count,
                Status = "PROCESSED",
            };
        }
    }
}
