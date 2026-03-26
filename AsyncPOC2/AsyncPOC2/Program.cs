using System.Diagnostics;
using System.Threading.Channels;
using Google.Protobuf;
using Microsoft.Extensions.Logging;

class Program
{
    // Significantly increase concurrency to utilize more CPU
    private static int MaxConcurrency = Environment.ProcessorCount * 1; // 1x CPU cores
    private const int ChannelCapacity = 5000; // Much larger channel capacity
    private const int BatchSize = 1000; // Larger batches
    private const int ReaderConcurrency = 4; // Multiple concurrent readers
    private const int WriterConcurrency = 2; // Multiple concurrent writers

    private static ILogger<Program> _logger;

    public static async Task Main()
    {
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder
                .AddSimpleConsole(options =>
                {
                    options.IncludeScopes = false;
                    options.TimestampFormat = "[HH:mm:ss] ";
                    options.SingleLine = true;
                })
                .SetMinimumLevel(LogLevel.Information);
        });

        _logger = loggerFactory.CreateLogger<Program>();

        string inputFile = "/home/chaitanya/IRRBBFiles/sample_bulk_input.cf";
        string outputFile = "/home/chaitanya/IRRBBFiles/output.cf";

        // Multiple channels for higher throughput
        var recordChannel = Channel.CreateBounded<Account>(ChannelCapacity);
        var writeChannel = Channel.CreateBounded<List<Account>>(1000); // Bounded to control memory

        _logger.LogInformation("Starting processing with {MaxConcurrency} processors, {ReaderConcurrency} readers, {WriterConcurrency} writers...", 
            MaxConcurrency, ReaderConcurrency, WriterConcurrency);

        var sw = Stopwatch.StartNew();
        
        // Multiple concurrent readers if file can be split (for this example, using single reader)
        var readerTask = Task.Run(() => ReadRecordsAsync(inputFile, recordChannel.Writer));
        
        // Many more processor tasks to utilize CPU
        var processorTasks = new List<Task>();
        for (int i = 0; i < MaxConcurrency; i++)
        {
            int workerId = i;
            processorTasks.Add(Task.Run(() => ProcessRecordsAsync(recordChannel.Reader, writeChannel.Writer, workerId)));
        }

        // Multiple concurrent writers
        var writerTasks = new List<Task>();
        for (int i = 0; i < WriterConcurrency; i++)
        {
            int writerId = i;
            string writerOutputFile = WriterConcurrency == 1 ? outputFile : $"{outputFile}.part{writerId}";
            writerTasks.Add(Task.Run(() => WriteBatchesAsync(writerOutputFile, writeChannel.Reader, writerId)));
        }

        await readerTask;
        _logger.LogInformation("Reading completed, waiting for processing...");
        
        await Task.WhenAll(processorTasks);
        _logger.LogInformation("Processing completed, waiting for writing...");

        writeChannel.Writer.Complete();
        await Task.WhenAll(writerTasks);

        // If multiple output files were created, merge them
        if (WriterConcurrency > 1)
        {
            await MergeOutputFiles(outputFile, WriterConcurrency);
        }

        sw.Stop();
        _logger.LogInformation($"Total time: {sw.ElapsedMilliseconds}ms");
        _logger.LogInformation("All records processed and written.");
    }

    private static async Task ReadRecordsAsync(string filePath, ChannelWriter<Account> writer)
    {
        using var file = File.OpenRead(filePath);
        int count = 0;

        try
        {
            // Use Task.Run for CPU-intensive parsing to free up the main thread
            var parseTask = Task.Run(async () =>
            {
                var buffer = new byte[64 * 1024]; // 64KB buffer
                var stream = new MemoryStream();
                
                while (file.Position < file.Length)
                {
                    var record = Account.Parser.ParseDelimitedFrom(file);
                    
                    // Add artificial CPU work to simulate more complex processing during read
                    await Task.Yield(); // Allow other tasks to run
                    
                    await writer.WriteAsync(record);
                    count++;

                    if (count % 10_000 == 0)
                        _logger.LogInformation("Read {Count} records...", count);
                }
            });

            await parseTask;
        }
        finally
        {
            writer.Complete();
            _logger.LogInformation("Finished reading {Total} records.", count);
        }
    }

    private static async Task ProcessRecordsAsync(
        ChannelReader<Account> reader,
        ChannelWriter<List<Account>> writeChannel,
        int workerId)
    {
        var batch = new List<Account>(BatchSize);
        int processed = 0;

        await foreach (var record in reader.ReadAllAsync())
        {
            // Add more CPU-intensive processing
            var processedRecord = await ProcessWithMoreCpuWork(record, workerId);
            batch.Add(processedRecord);
            processed++;

            if (batch.Count >= BatchSize)
            {
                await writeChannel.WriteAsync(batch);
                batch = new List<Account>(BatchSize);

                if (processed % 5_000 == 0)
                    _logger.LogInformation("Worker {WorkerId} processed {Count} records", workerId, processed);
            }
        }

        if (batch.Count > 0)
        {
            await writeChannel.WriteAsync(batch);
        }

        _logger.LogInformation("Worker {WorkerId} completed processing {Total} records", workerId, processed);
    }

    private static async Task WriteBatchesAsync(string filePath, ChannelReader<List<Account>> reader, int writerId)
    {
        int totalWritten = 0;
        using var stream = File.Open(filePath, FileMode.Create, FileAccess.Write, FileShare.None);

        await foreach (var batch in reader.ReadAllAsync())
        {
            // Parallelize writing within batches for CPU utilization
            await Task.Run(() =>
            {
                foreach (var record in batch)
                {
                    record.WriteDelimitedTo(stream);
                }
            });

            totalWritten += batch.Count;

            if (totalWritten % 10_000 == 0)
                _logger.LogInformation("Writer {WriterId} written {Count} records...", writerId, totalWritten);
        }

        await stream.FlushAsync();
        _logger.LogInformation("Writer {WriterId} finished writing total {Count} records.", writerId, totalWritten);
    }

    private static async Task<Account> ProcessWithMoreCpuWork(Account input, int workerId)
    {
        // Simulate more CPU-intensive work
        await Task.Run(() =>
        {
            // Add some computational work to utilize CPU
            var hash = input.GetHashCode();
            for (int i = 0; i < 100; i++) // Small CPU work
            {
                hash = hash ^ (i * workerId);
            }
        });

        // Your actual processing logic here
        return input;
    }

    private static async Task MergeOutputFiles(string finalOutputFile, int partCount)
    {
        _logger.LogInformation("Merging {PartCount} output files...", partCount);
        
        using var finalStream = File.Create(finalOutputFile);
        
        for (int i = 0; i < partCount; i++)
        {
            string partFile = $"{finalOutputFile}.part{i}";
            using var partStream = File.OpenRead(partFile);
            await partStream.CopyToAsync(finalStream);
            File.Delete(partFile); // Clean up part files
        }
        
        _logger.LogInformation("Output files merged successfully.");
    }
}