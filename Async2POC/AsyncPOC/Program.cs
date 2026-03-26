using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using Google.Protobuf;

namespace BinaryAccountProcessor
{
    // // Represent an individual cashflow
    // public class Cashflow
    // {
    //     public decimal Principal { get; set; }
    //     public decimal Interest { get; set; }
    //     public long CfDate { get; set; }
    // }

    // Represents an individual account
    // public class Account
    // {
    //     public string AccNum { get; set; }
    //     public string ccyCd { get; set; }
    //     public int LLGID { get; set; }
    //     public string Benchmark { get; set; }
    //     public decimal Cap { get; set; }
    //     public decimal Floor { get; set; }
    //     public decimal IntRate { get; set; }
    //     public decimal SpreadIntRate { get; set; }
    //     public string Agency { get; set; }
    //     public string ExternalRating { get; set; }
    //     public List<Cashflow> Cashflow { get; set; }
    //     public List<Cashflow> SpreadCashflow { get; set; }
    //
    //     /// <summary>
    //     /// Writes the current Account object's data to a BinaryWriter.
    //     /// </summary>
    //     /// <param name="writer">The BinaryWriter to write to.</param>
    //     public void WriteTo(BinaryWriter writer)
    //     {
    //         writer.Write(AccNum);
    //         writer.Write(ccyCd);
    //         writer.Write(LLGID);
    //         writer.Write(Benchmark);
    //         writer.Write(Cap);
    //         writer.Write(Floor);
    //         writer.Write(IntRate);
    //         writer.Write(SpreadIntRate);
    //         writer.Write(Agency);
    //         writer.Write(ExternalRating);
    //     }
    //
    //     /// <summary>
    //     /// Reads an Account object's data from a BinaryReader.
    //     /// </summary>
    //     /// <param name="reader">The BinaryReader to read from.</param>
    //     /// <returns>A new Account object, or null if the end of the stream is reached.</returns>
    //     public static Account ReadFrom(BinaryReader reader)
    //     {
    //         try
    //         {
    //             string accNum = reader.ReadString();
    //             string ccyCd = reader.ReadString();
    //             int llgId = reader.ReadInt32();
    //             string benchmark = reader.ReadString();
    //             decimal cap = reader.ReadDecimal();
    //             decimal floor = reader.ReadDecimal();
    //             decimal intRate = reader.ReadDecimal();
    //             decimal spreadIntRate = reader.ReadDecimal();
    //             string agency = reader.ReadString();
    //             string externalRating = reader.ReadString();
    //
    //             return new Account
    //             {
    //                 AccNum = accNum,
    //                 ccyCd = ccyCd,
    //                 LLGID = llgId,
    //                 Benchmark = benchmark,
    //                 Cap = cap,
    //                 Floor = floor,
    //                 IntRate = intRate,
    //                 SpreadIntRate = spreadIntRate,
    //                 Agency = agency,
    //                 ExternalRating = externalRating
    //             };
    //         }
    //         catch (EndOfStreamException)
    //         {
    //             return null;
    //         }
    //     }
    // }

    public class Program
    {
        private const string InputFileName = "accounts_input.cf";
        private const string OutputFileName = "accounts_output.cf";
        private const int NumberOfSampleAccounts = 10_000_000;
        private const int ChannelCapacity = 1000;
        private const int ReadBatchSize = 1000;

        // private const int ProcessBatchSize = 500;
        private const int WriteBatchSize = 1000;

        private const int ReadBufferSize = 256 * 1024; // 256KB
        private const int WriteBufferSize = 256 * 1024; // 256KB

        private static readonly ConcurrentDictionary<string, Stopwatch> _performanceMetrics = new();

        private static int NumberOfProcessorTasks => Environment.ProcessorCount;

        public static async Task Main1(string[] args)
        {
            //await GenerateSingleAccountWithCashflowsAsync(@"D:\AccBatch\Input\sample_ten_thou_records.cf");
        }

        //private static async Task GenerateSingleAccountWithCashflowsAsync(string filePath)
        //{
        //    const int CashflowsPerAccount = 35_000;
        //    const int recordCount = 1_00_000;
        //    var startDate = new DateTime(2024, 3, 27).ToTimestampUtc();

        //    try
        //    {
        //        StartMetric("qwerty");
        //        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, WriteBufferSize, useAsync: true);

        //        var account = new Account
        //        {
        //            AccNum = "994000011743",
        //            CcyCd = "AED",
        //            LLGID = 1301,
        //            Benchmark = "",
        //            Cap = 0,
        //            Floor = 0,
        //            IntRate = 2,
        //            SpreadIntRate = 0,
        //            Agency = "0",
        //            ExternalRating = "2",

        //        };

        //        account.Cashflow.Add(new Cashflow { Principal = 352.4071786301365, Interest = 4840.632821369863, Cfdate = new DateTime(2024, 3, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 19.169041782878594, Interest = 5173.870958217121, Cfdate = new DateTime(2024, 4, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 186.09961570478845, Interest = 5006.9403842952115, Cfdate = new DateTime(2024, 5, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 19.51771731066583, Interest = 5173.522282689334, Cfdate = new DateTime(2024, 6, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 186.43761680015632, Interest = 5006.602383199844, Cfdate = new DateTime(2024, 7, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 19.86755924805948, Interest = 5173.1724407519405, Cfdate = new DateTime(2024, 8, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 19.9013068829463, Interest = 5173.138693117054, Cfdate = new DateTime(2024, 9, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 186.80946307346858, Interest = 5006.230536926531, Cfdate = new DateTime(2024, 10, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 20.25243202643378, Interest = 5172.787567973566, Cfdate = new DateTime(2024, 11, 27).ToTimestampUtc() });
        //        account.Cashflow.Add(new Cashflow { Principal = 187.14983879144074, Interest = 5005.890161208559, Cfdate = new DateTime(2024, 12, 27).ToTimestampUtc() });

        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 3, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 4, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 5, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 6, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 7, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 8, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 9, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 10, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 11, 27).ToTimestampUtc() });
        //        account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = new DateTime(2024, 12, 27).ToTimestampUtc() });

        //        try
        //        {
        //            for (int i = 1; i <= recordCount; i++)
        //            {
        //                account.AccNum += i.ToString();

        //                account.WriteDelimitedTo(fs);

        //                Console.Write($"\rRecords processed: {i}");
        //                Console.WriteLine();
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            Console.Error.WriteLine($"Error writing account {account.AccNum}: {ex.Message}");
        //            throw;
        //        }

        //        await fs.FlushAsync();
        //        Console.WriteLine($"Writing completed in {StopMetric("qwerty").TotalMilliseconds} ms");
        //        Console.WriteLine($"Successfully generated one account with {CashflowsPerAccount} cashflows to {filePath}");
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.Error.WriteLine($"Error generating sample file: {ex.Message}");
        //        throw;
        //    }
        //    finally
        //    {
        //        Console.WriteLine("Writing completed in " + StopMetric("Write").TotalMilliseconds + "ms");
        //    }
        //}

        //public static async Task Main(string[] args)
        //{
        //    GenerateSingleAccountWithCashflowsAsync(@"D:\AccBatch\Input\sample_output_bulk.cf");

        //    Console.WriteLine("Starting Optimized Concurrent Account Processor...");
        //    Console.WriteLine($"Using {NumberOfProcessorTasks} processor threads");

        //    var accountsToProcessChannel = Channel.CreateBounded<Account[]>(new BoundedChannelOptions(ChannelCapacity)
        //    {
        //        FullMode = BoundedChannelFullMode.Wait,
        //        SingleReader = false,
        //        SingleWriter = true
        //    });

        //    var processedAccountsChannel = Channel.CreateBounded<Account[]>(new BoundedChannelOptions(ChannelCapacity)
        //    {
        //        FullMode = BoundedChannelFullMode.Wait,
        //        SingleReader = true,
        //        SingleWriter = false
        //    });

        //    using var cancellationTokenSource = new CancellationTokenSource();
        //    var cancellationToken = cancellationTokenSource.Token;

        //    try
        //    {
        //        StartMetric("Total");

        //        // 1. Generate sample input file
        //        // StartMetric("FileGeneration");
        //        // Console.WriteLine(
        //        //     $"Generating sample input file: {InputFileName} with {NumberOfSampleAccounts:N0} accounts...");
        //        // await GenerateSampleInputFileAsync(InputFileName, NumberOfSampleAccounts);
        //        // var generationTime = StopMetric("FileGeneration");
        //        // Console.WriteLine($"Sample file generated in {generationTime.TotalSeconds:F2} seconds");

        //        StartMetric("Processing");

        //        // Create and start tasks
        //        var readerTask = Task.Run(async () =>
        //                await ReadAccountsAndEnqueueAsync(InputFileName, accountsToProcessChannel.Writer,
        //                    cancellationToken),
        //            cancellationToken);

        //        var processorTasks = new List<Task>();
        //        for (int i = 0; i < NumberOfProcessorTasks; i++)
        //        {
        //            processorTasks.Add(Task.Run(async () =>
        //                    await ProcessAndEnqueueAsync(accountsToProcessChannel.Reader,
        //                        processedAccountsChannel.Writer, cancellationToken),
        //                cancellationToken));
        //        }

        //        var writerTask = Task.Run(async () =>
        //                await WriteProcessedAccountsAsync(OutputFileName, processedAccountsChannel.Reader,
        //                    cancellationToken),
        //            cancellationToken);

        //        Console.WriteLine("Concurrent processing initiated...");
        //        Console.WriteLine($"  Reader thread: Active");
        //        Console.WriteLine($"  Processor threads: {NumberOfProcessorTasks} Active");
        //        Console.WriteLine($"  Writer thread: Active");

        //        // Wait for completion
        //        await readerTask;
        //        accountsToProcessChannel.Writer.Complete();
        //        Console.WriteLine("Reader finished");

        //        await Task.WhenAll(processorTasks);
        //        processedAccountsChannel.Writer.Complete();
        //        Console.WriteLine("All processors finished");

        //        await writerTask;
        //        Console.WriteLine("Writer finished");

        //        var processingTime = StopMetric("Processing");
        //        var totalTime = StopMetric("Total");

        //        Console.WriteLine($"\nPerformance Summary:");
        //        // Console.WriteLine($"File Generation: {generationTime.TotalSeconds:F2} seconds");
        //        Console.WriteLine($"  Processing Time: {processingTime.TotalSeconds:F2} seconds");
        //        Console.WriteLine($"  Total Time: {totalTime.TotalSeconds:F2} seconds");
        //        Console.WriteLine(
        //            $"  Throughput: {NumberOfSampleAccounts / processingTime.TotalSeconds:N0} accounts/second");
        //        Console.WriteLine("\nAccount processing completed successfully!");
        //    }
        //    catch (OperationCanceledException)
        //    {
        //        Console.WriteLine("\nOperation cancelled.");
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.Error.WriteLine($"An unexpected error occurred: {ex.Message}");
        //        Console.Error.WriteLine(ex.StackTrace);
        //    }
        //    finally
        //    {
        //        cancellationTokenSource.Cancel();
        //        Console.WriteLine("Press any key to exit.");
        //        Console.ReadKey();
        //    }
        //}

        private static async Task ReadAccountsAndEnqueueAsync(
            string filePath,
            ChannelWriter<Account[]> writer,
            CancellationToken token
        )
        {
            StartMetric("Reading");
            long accountsRead = 0;

            try
            {
                await using var fs = new FileStream(
                    filePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    ReadBufferSize,
                    useAsync: true
                );

                var batch = new List<Account>(ReadBatchSize);

                while (!token.IsCancellationRequested && fs.Position < fs.Length)
                {
                    try
                    {
                        var account = Account.Parser.ParseDelimitedFrom(fs);
                        if (account == null)
                            break;

                        batch.Add(account);
                        accountsRead++;

                        if (batch.Count >= ReadBatchSize)
                        {
                            await writer.WriteAsync(batch.ToArray(), token);
                            batch.Clear();

                            if (accountsRead % 100000 == 0)
                            {
                                Console.WriteLine($"  Read {accountsRead:N0} accounts...");
                            }
                        }
                    }
                    catch (Google.Protobuf.InvalidProtocolBufferException ex)
                    {
                        Console.Error.WriteLine(
                            $"Protobuf parsing error at account {accountsRead + 1}: {ex.Message}"
                        );
                        Console.Error.WriteLine(
                            $"Stream position: {fs.Position}, Stream length: {fs.Length}"
                        );

                        // Log some bytes around the current position for debugging
                        if (fs.Position > 0)
                        {
                            var currentPos = fs.Position;
                            fs.Seek(Math.Max(0, currentPos - 20), SeekOrigin.Begin);
                            var buffer = new byte[40];
                            var bytesRead = await fs.ReadAsync(buffer, 0, buffer.Length, token);
                            Console.Error.WriteLine(
                                $"Bytes around error position: {Convert.ToHexString(buffer, 0, bytesRead)}"
                            );
                        }

                        throw; // Re-throw to stop processing
                    }
                }

                // Write remaining accounts
                if (batch.Count > 0)
                {
                    await writer.WriteAsync(batch.ToArray(), token);
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Read operation cancelled.");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error in reader task: {ex.Message}");
                throw;
            }
            finally
            {
                var readTime = StopMetric("Reading");
                Console.WriteLine(
                    $"Reading completed: {accountsRead:N0} accounts in {readTime.TotalSeconds:F2} seconds"
                );
            }
        }

        /// <summary>
        /// Processes account batches using parallel processing within each batch
        /// </summary>
        private static async Task ProcessAndEnqueueAsync(
            ChannelReader<Account[]> reader,
            ChannelWriter<Account[]> writer,
            CancellationToken token
        )
        {
            long accountsProcessed = 0;

            try
            {
                await foreach (var accountBatch in reader.ReadAllAsync(token))
                {
                    // Process each account in the batch sequentially
                    // This is efficient because ProcessAccountAsync returns a completed ValueTask
                    for (int i = 0; i < accountBatch.Length; i++)
                    {
                        accountBatch[i] = await ProcessAccountAsync(accountBatch[i]);
                    }

                    await writer.WriteAsync(accountBatch, token);
                    accountsProcessed += accountBatch.Length;
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Processing operation cancelled.");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error in processor task: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Writes processed account batches to file
        /// </summary>
        private static async Task WriteProcessedAccountsAsync(
            string filePath,
            ChannelReader<Account[]> reader,
            CancellationToken token
        )
        {
            StartMetric("Writing");
            long accountsWritten = 0;
            long totalBytes = 0;

            try
            {
                await using var fs = new FileStream(
                    filePath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    WriteBufferSize,
                    useAsync: true
                );
                await using var writer = new BinaryWriter(fs);

                await foreach (var accountBatch in reader.ReadAllAsync(token))
                {
                    foreach (var account in accountBatch)
                    {
                        account.WriteDelimitedTo(fs);
                        accountsWritten++;
                    }

                    totalBytes = fs.Position;

                    // Flush periodically for very large files
                    if (totalBytes % (50 * 1024 * 1024) == 0) // Flush every 50 MB
                    {
                        await fs.FlushAsync(token);
                    }

                    if (accountsWritten % 100000 == 0)
                    {
                        Console.WriteLine(
                            $"  Written {accountsWritten:N0} accounts ({totalBytes / (1024 * 1024):N0} MB)..."
                        );
                    }
                }

                await fs.FlushAsync(token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Write operation cancelled.");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error in writer task: {ex.Message}");
                throw;
            }
            finally
            {
                var writeTime = StopMetric("Writing");
                Console.WriteLine(
                    $"Writing completed: {accountsWritten:N0} accounts in {writeTime.TotalSeconds:F2} seconds"
                );
            }
        }

        //private static async Task GenerateSampleInputFileAsync(string filePath, int count)
        //{
        //    string[] currencies = ["USD", "EUR", "GBP", "JPY", "CHF"];
        //    string[] agencies = ["Moody's", "S&P", "Fitch"];
        //    string[] ratings = ["AAA", "AA+", "AA", "AA-", "A+", "A", "A-", "BBB+"];
        //    string[] benchmarks = ["FIXED", "FLOAT", "INDEX", "BOND", "ETF", "LOAN", "OTHER"];
        //    var baseDate = DateTime.Now;
        //    const int CashflowsPerAccount = 10;

        //    var random = new Random();

        //    try
        //    {
        //        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None,
        //            WriteBufferSize, useAsync: true);

        //        var batch = new List<Account>(WriteBatchSize);

        //        for (int i = 1; i <= count; i++)
        //        {
        //            var account = new Account
        //            {
        //                AccNum = $"Acc_{1000 + i}",
        //                CcyCd = currencies[random.Next(currencies.Length)],
        //                LLGID = 1000 + (i % 10),
        //                Benchmark = benchmarks[random.Next(benchmarks.Length)],
        //                Cap = Math.Round((random.NextDouble() * 10.0), 4),
        //                Floor = Math.Round((random.NextDouble() * 2.0), 4),
        //                IntRate = Math.Round((random.NextDouble() * 8.0), 4),
        //                SpreadIntRate = Math.Round((random.NextDouble() * 2.0), 4),
        //                Agency = agencies[random.Next(agencies.Length)],
        //                ExternalRating = ratings[random.Next(ratings.Length)]
        //            };

        //            for (int j = 0; j < CashflowsPerAccount; j++)
        //            {
        //                var cashflow = new Cashflow
        //                {
        //                    Principal = 1000 + (i % 100) * 10,
        //                    Interest = (1000 + (i % 100) * 10) * account.IntRate / 12,
        //                    Cfdate = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(
        //                        baseDate.AddMonths(j).ToUniversalTime())
        //                };
        //                account.Cashflow.Add(cashflow);

        //                // Generate spread cashflows
        //                var spreadCashflow = new Cashflow
        //                {
        //                    Principal = cashflow.Principal,
        //                    Interest = cashflow.Principal * account.SpreadIntRate / 12,
        //                    Cfdate = cashflow.Cfdate
        //                };
        //                account.SpreadCashflow.Add(spreadCashflow);
        //            }

        //            batch.Add(account);

        //            if (batch.Count >= WriteBatchSize)
        //            {
        //                // Write batch with proper error handling
        //                foreach (var acc in batch)
        //                {
        //                    try
        //                    {
        //                        acc.WriteDelimitedTo(fs);
        //                    }
        //                    catch (Exception ex)
        //                    {
        //                        Console.Error.WriteLine($"Error writing account {acc.AccNum}: {ex.Message}");
        //                        throw;
        //                    }
        //                }

        //                batch.Clear();

        //                // Force flush to ensure data is written
        //                await fs.FlushAsync();

        //                if (i % 500000 == 0)
        //                {
        //                    Console.WriteLine($"  Generated {i:N0} accounts...");
        //                }
        //            }
        //        }

        //        // Write remaining accounts
        //        foreach (var acc in batch)
        //        {
        //            try
        //            {
        //                acc.WriteDelimitedTo(fs);
        //            }
        //            catch (Exception ex)
        //            {
        //                Console.Error.WriteLine($"Error writing final account {acc.AccNum}: {ex.Message}");
        //                throw;
        //            }
        //        }

        //        // Final flush to ensure all data is written
        //        await fs.FlushAsync();

        //        Console.WriteLine($"Successfully generated {count:N0} accounts to {filePath}");
        //        // await ValidateGeneratedFile(filePath); // Validate the file for correctness
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.Error.WriteLine($"Error generating sample file: {ex.Message}");
        //        throw;
        //    }
        //}

        /// <summary>
        /// Optimized account processing using ValueTask for better performance
        /// </summary>
        private static ValueTask<Account> ProcessAccountAsync(Account account)
        {
            // Since this is actually synchronous work, use ValueTask to avoid allocation
            account.IntRate *= 1.15;

            // Add some additional processing to simulate real work
            if (account.IntRate > 10.0)
            {
                account.IntRate = 10.0; // Cap at 10%
            }

            return new ValueTask<Account>(account);
        }

        // Performance monitoring utilities
        private static void StartMetric(string name)
        {
            var sw = new Stopwatch();
            sw.Start();
            _performanceMetrics.TryAdd(name, sw);
        }

        private static TimeSpan StopMetric(string name)
        {
            if (_performanceMetrics.TryRemove(name, out var sw))
            {
                sw.Stop();
                return sw.Elapsed;
            }

            return TimeSpan.Zero;
        }

        // Add this after file generation to verify the file
        private static async Task ValidateGeneratedFile(string filePath)
        {
            try
            {
                await using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                int count = 0;

                while (true)
                {
                    var account = Account.Parser.ParseDelimitedFrom(fs);
                    if (account == null)
                        break;
                    count++;

                    if (count % 100000 == 0)
                    {
                        Console.WriteLine($"  Validated {count:N0} accounts...");
                    }
                }

                Console.WriteLine($"File validation successful: {count:N0} accounts found");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"File validation failed: {ex.Message}");
                throw;
            }
        }
    }
}
