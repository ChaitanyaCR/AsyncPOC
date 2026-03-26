using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Threading.Channels;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq; // For Sum, GroupBy etc.

// Assume AccountMessage now has an LLGID property
public class AccountMessage
{
    public int AccountId { get; set; }
    public string Name { get; set; }
    public double Balance { get; set; } // Using double for simplicity
    public bool IsActive { get; set; }
    public string LLGID { get; set; } // Added LLGID property

    public const int FixedSize = 4 + 50 + 8 + 1 + 10; // Assuming 10 bytes for LLGID string

    public static async ValueTask<AccountMessage> ReadFromAsync(Stream stream)
    {
        var msg = new AccountMessage();
        var readerBuffer = new byte[FixedSize];
        int bytesRead = 0;
        int totalBytesRead = 0;

        while (totalBytesRead < FixedSize && (bytesRead = await stream.ReadAsync(readerBuffer, totalBytesRead, FixedSize - totalBytesRead).ConfigureAwait(false)) > 0)
        {
            totalBytesRead += bytesRead;
        }

        if (totalBytesRead < FixedSize)
        {
            throw new EndOfStreamException("Could not read a complete account message.");
        }

        using (var ms = new MemoryStream(readerBuffer))
        using (var reader = new BinaryReader(ms, Encoding.UTF8, leaveOpen: true))
        {
            msg.AccountId = reader.ReadInt32();
            byte[] nameBytes = reader.ReadBytes(50);
            msg.Name = Encoding.UTF8.GetString(nameBytes).TrimEnd('\0');
            msg.Balance = reader.ReadDouble();
            msg.IsActive = reader.ReadBoolean();
            byte[] llgidBytes = reader.ReadBytes(10); // Read LLGID
            msg.LLGID = Encoding.UTF8.GetString(llgidBytes).TrimEnd('\0');
        }
        return msg;
    }

    // No need for WriteToAsync if we're only summing.
    // Included for completeness/dummy file creation
    public async ValueTask WriteToAsync(Stream stream)
    {
        using (var ms = new MemoryStream(FixedSize))
        using (var writer = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(AccountId);
            byte[] nameBytes = Encoding.UTF8.GetBytes(Name);
            if (nameBytes.Length > 50) writer.Write(nameBytes, 0, 50);
            else { writer.Write(nameBytes); for (int i = 0; i < 50 - nameBytes.Length; i++) writer.Write((byte)0); }
            writer.Write(Balance);
            writer.Write(IsActive);
            byte[] llgidBytes = Encoding.UTF8.GetBytes(LLGID); // Write LLGID
            if (llgidBytes.Length > 10) writer.Write(llgidBytes, 0, 10);
            else { writer.Write(llgidBytes); for (int i = 0; i < 10 - llgidBytes.Length; i++) writer.Write((byte)0); }

            writer.Flush();
            ms.Position = 0;
            await ms.CopyToAsync(stream).ConfigureAwait(false);
        }
    }
}

public static class AccountBalancer
{
    private const int FileStreamBufferSize = 8192;
    private const int ChannelCapacity = 100;
    private static readonly int MaxDegreeOfProcessingParallelism = Environment.ProcessorCount;

    public static async Task<ConcurrentDictionary<string, double>> CalculateGroupedBalancesAsync(string inputFilePath)
    {
        Console.WriteLine($"Starting async/parallel balance calculation for {inputFilePath}...");
        var stopwatch = Stopwatch.StartNew();

        // Channel for raw accounts after reading
        var readChannel = Channel.CreateBounded<AccountMessage>(new BoundedChannelOptions(ChannelCapacity)
        {
            SingleReader = false, // Multiple processors will read
            SingleWriter = true,  // Only one reader (file producer)
            FullMode = BoundedChannelFullMode.Wait
        });

        // Channel for intermediate results (LLGID, Balance)
        // We'll process in chunks to reduce contention on the final dictionary
        var intermediateChannel = Channel.CreateBounded<IEnumerable<(string Llgid, double Balance)>>(new BoundedChannelOptions(ChannelCapacity)
        {
            SingleReader = true, // One final aggregator
            SingleWriter = false, // Multiple processors write to here
            FullMode = BoundedChannelFullMode.Wait
        });


        // Task 1: Producer - Asynchronously read from file
        var readerTask = Task.Run(async () =>
        {
            long bytesRead = 0;
            try
            {
                using (var inputStream = new FileStream(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.Read, FileStreamBufferSize, useAsync: true))
                {
                    long fileLength = inputStream.Length;
                    while (bytesRead + AccountMessage.FixedSize <= fileLength)
                    {
                        var account = await AccountMessage.ReadFromAsync(inputStream).ConfigureAwait(false);
                        Console.WriteLine("Read: "+account.AccountId);
                        await readChannel.Writer.WriteAsync(account).ConfigureAwait(false);
                        bytesRead += AccountMessage.FixedSize;
                    }
                }
            }
            catch (EndOfStreamException)
            {
                Console.WriteLine("Reached end of input file or a truncated record.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading file: {ex.Message}");
            }
            finally
            {
                readChannel.Writer.Complete(); // Signal that no more messages will be written
            }
            Console.WriteLine($"Reader finished. Total bytes read: {bytesRead}");
        });

        // Task 2: Consumers - Process messages in parallel and produce intermediate groups
        var processingTasks = new List<Task>();
        // Using a buffer here to reduce the number of writes to intermediateChannel
        const int ProcessingBatchSize = 100; // Process 100 accounts, then send their (LLGID, Balance) pairs
        for (int i = 0; i < MaxDegreeOfProcessingParallelism; i++)
        {
            processingTasks.Add(Task.Run(async () =>
            {
                var batch = new List<(string Llgid, double Balance)>(ProcessingBatchSize);
                await foreach (var account in readChannel.Reader.ReadAllAsync().ConfigureAwait(false))
                {
                    // No complex processing here, just extraction for grouping
                    Console.WriteLine($"PROCESSING: {account.AccountId}");
                    batch.Add((account.LLGID, account.Balance));

                    if (batch.Count >= ProcessingBatchSize)
                    {
                        // Send the batch to the aggregator
                        await intermediateChannel.Writer.WriteAsync(batch.ToList()).ConfigureAwait(false); // ToList() creates a new list
                        batch.Clear();
                    }
                }
                // Send any remaining items in the last batch
                if (batch.Count > 0)
                {
                    await intermediateChannel.Writer.WriteAsync(batch.ToList()).ConfigureAwait(false);
                }
            }));
        }

        // Task 3: Final Aggregator - Consume intermediate groups and sum balances
        var finalResult = new ConcurrentDictionary<string, double>();
        var aggregatorTask = Task.Run(async () =>
        {
            await foreach (var batch in intermediateChannel.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                foreach (var item in batch)
                {
                    // Using ConcurrentDictionary's AddOrUpdate for thread-safe updates
                    finalResult.AddOrUpdate(
                        item.Llgid,
                        item.Balance, // Value if key is new
                        (key, oldValue) => oldValue + item.Balance // Update function if key exists
                    );
                }
            }
        });

        // Wait for all stages to complete
        await readerTask; // Wait for reader to finish producing
        await Task.WhenAll(processingTasks); // Wait for all processors to finish
        intermediateChannel.Writer.Complete(); // Signal to aggregator no more intermediate results
        await aggregatorTask; // Wait for aggregator to finish

        stopwatch.Stop();
        Console.WriteLine($"Async/Parallel balance calculation finished in {stopwatch.ElapsedMilliseconds} ms.");
        return finalResult;
    }
}

public static class Program
{
    public static async Task Main(string[] args)
    {
        string inputFileName = "accounts_with_llgid.bin";

        // Create a dummy binary file for testing
        CreateDummyBinaryFile(inputFileName, 50000); // 500,000 records

        var groupedBalances = await AccountBalancer.CalculateGroupedBalancesAsync(inputFileName);

        Console.WriteLine("\n--- Grouped Balances ---");
        // Print top N groups for brevity
        foreach (var entry in groupedBalances.OrderByDescending(x => x.Value).Take(10))
        {
            Console.WriteLine($"LLGID: {entry.Key}, Total Balance: {entry.Value:F2}");
        }
        Console.WriteLine($"Total unique LLGIDs: {groupedBalances.Count}");
    }

    private static void CreateDummyBinaryFile(string fileName, int numRecords)
    {
        using (var fs = new FileStream(fileName, FileMode.Create, FileAccess.Write))
        using (var writer = new BinaryWriter(fs, Encoding.UTF8))
        {
            for (int i = 0; i < numRecords; i++)
            {
                var account = new AccountMessage
                {
                    AccountId = 1000 + i,
                    Name = $"User_{i:D5}",
                    // Balance = 100.50 + i * 0.1,
                    Balance = 100.50 + i,
                    IsActive = (i % 2 == 0),
                    LLGID = $"LLG{(i % 2):D3}" // Assign to 100 different LLGIDs
                };
                writer.Write(account.AccountId);
                byte[] nameBytes = Encoding.UTF8.GetBytes(account.Name);
                if (nameBytes.Length > 50) writer.Write(nameBytes, 0, 50);
                else { writer.Write(nameBytes); for (int j = 0; j < 50 - nameBytes.Length; j++) writer.Write((byte)0); }
                writer.Write(account.Balance);
                writer.Write(account.IsActive);
                byte[] llgidBytes = Encoding.UTF8.GetBytes(account.LLGID);
                if (llgidBytes.Length > 10) writer.Write(llgidBytes, 0, 10);
                else { writer.Write(llgidBytes); for (int j = 0; j < 10 - llgidBytes.Length; j++) writer.Write((byte)0); }
            }
        }
        Console.WriteLine($"Created dummy file: {fileName} with {numRecords} records.");
    }
}