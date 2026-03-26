using System.Collections.Concurrent;
using System.Diagnostics;
using Google.Protobuf;

namespace AsyncPOC
{
    public class BinaryAccountProcessor
    {
        private const int WriteBufferSize = 256 * 1024; // 256KB

        private static readonly ConcurrentDictionary<string, Stopwatch> _performanceMetrics = new();

        public static async Task Main2(string[] args)
        {
            await GenerateMatAccountsAsync(@"D:\AccountLevelBatch\Input\single_mat.cf");
            //await GenerateNonMatAccountsAsync(@"D:\AccountLevelBatch\Input\fcy_three_account.cf");
            //await GenerateAccountsInTxtAsync(@"D:\IRRBB\AccountLevelBatch\Input\single_mat_record_nm.txt");
        }

        //private static async Task GenerateAccountsInTxtAsync(string filePath)
        //{
        //    const int accountCount = 1;
        //    var rnd = new Random();

        //    try
        //    {
        //        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 8192, useAsync: true);
        //        using var writer = new StreamWriter(fs);

        //        // Write header (you can adjust these based on actual field names)
        //        await writer.WriteLineAsync("AccNum|CcyCd|LLGID|Benchmark|Cap|Floor|IntRate|SpreadIntRate|Agency|ExternalRating|AccOpenDate|NextReprDate|MatDate|ReprFreq|Principal|Interest|Cfdate");

        //        for (int i = 1; i <= accountCount; i++)
        //        {
        //            var account = new Account
        //            {
        //                AccNum = $"99100015923{i:D2}",
        //                CcyCd = "AED",
        //                LLGID = 5205,
        //                Benchmark = "FIXED",
        //                Cap = 0,
        //                Floor = 0,
        //                IntRate = 9.61047,
        //                SpreadIntRate = 4.55,
        //                Agency = "",
        //                ExternalRating = "4+",
        //                AccOpenDate = new DateTime(2022, 10, 10).ToTimestampUtc(),
        //                NextReprDate = new DateTime(2024, 4, 19).ToTimestampUtc(),
        //                MatDate = new DateTime(2024, 3, 12).ToTimestampUtc(),
        //                ReprFreq = "",
        //            };

        //            double principal = GenerateRandomDecimal(rnd, 1_000_000.0, 10_000_000.0, 9);

        //            var cf = new Cashflow
        //            {
        //                Principal = principal,
        //                Interest = 0,
        //                Cfdate = new DateTime(1900, 01, 01).ToTimestampUtc()
        //            };

        //            // Write single line combining account + cashflow info
        //            string line = string.Join("|", new object[]
        //            {
        //        account.AccNum,
        //        account.CcyCd,
        //        account.LLGID,
        //        account.Benchmark,
        //        account.Cap,
        //        account.Floor,
        //        account.IntRate,
        //        account.SpreadIntRate,
        //        account.Agency,
        //        account.ExternalRating,
        //        account.AccOpenDate,
        //        account.NextReprDate,
        //        account.MatDate,
        //        account.ReprFreq,
        //        cf.Principal,
        //        cf.Interest,
        //        cf.Cfdate
        //            });

        //            await writer.WriteLineAsync(line);
        //            Console.Write($"\rRecords processed: {i}");
        //        }

        //        Console.WriteLine();
        //        Console.ForegroundColor = ConsoleColor.Green;
        //        Console.WriteLine($"Successfully generated {accountCount} records");
        //        Console.ResetColor();

        //        await writer.FlushAsync();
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

        //private static async Task GenerateNonMatAccountsAsync(string filePath)
        //{
        //    const int accountCount = 3;
        //    var rnd = new Random(); // move Random outside loop to avoid repeating values

        //    string[] ccy = ["GBP", "CAD", "EUR"];

        //    try
        //    {
        //        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, WriteBufferSize, useAsync: true);

        //        for (int i = 1; i <= accountCount; i++)
        //        {
        //            var account = new Account
        //            {
        //                AccNum = $"99100015923{i:D2}",
        //                CcyCd = ccy[i - 1],
        //                LLGID = 5205,
        //                Benchmark = "FIXED",
        //                Cap = 0,
        //                Floor = 0,
        //                IntRate = 9.61047,
        //                SpreadIntRate = 4.55,
        //                Agency = "",
        //                ExternalRating = "4+",
        //                AccOpenDate = new DateTime(2022, 10, 10).ToTimestampUtc(),
        //                NextReprDate = new DateTime(2024, 4, 19).ToTimestampUtc(),
        //                MatDate = new DateTime(2024, 3, 12).ToTimestampUtc(),
        //                ReprFreq = "",
        //            };

        //            double principal = GenerateRandomDecimal(rnd, 1_000_000.0, 10_000_000.0, 9); // random decimal

        //            account.Cashflow.Add(new Cashflow
        //            {
        //                Principal = principal,
        //                Interest = 0,
        //                Cfdate = new DateTime(1900, 01, 01).ToTimestampUtc()
        //            });

        //            try
        //            {
        //                account.WriteDelimitedTo(fs);
        //                Console.Write($"\rRecords processed: {i}");
        //            }
        //            catch (Exception ex)
        //            {
        //                Console.Error.WriteLine($"Error writing account {account.AccNum}: {ex.Message}");
        //                throw;
        //            }
        //        }

        //        Console.WriteLine();
        //        Console.ForegroundColor = ConsoleColor.Green;
        //        Console.WriteLine($"Successfully generated {accountCount} records");
        //        Console.ResetColor();

        //        await fs.FlushAsync();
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

        //private static async Task GenerateMatAccountsAsync(string filePath)
        //{
        //    string GenerateAccountNumber(Random rnd, int length = 12)
        //    {
        //        var sb = new StringBuilder(length);
        //        for (int i = 0; i < length; i++)
        //            sb.Append(rnd.Next(0, 10)); // append a random digit 0–9
        //        return sb.ToString();
        //    }

        //    const int cashflowCount = 100;
        //    var rnd = new Random(); // move Random outside loop to avoid repeating values

        //    try
        //    {
        //        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, WriteBufferSize, useAsync: true);

        //        var account = new Account
        //        {
        //            AccNum = GenerateAccountNumber(rnd),
        //            CcyCd = "AED",
        //            LLGID = 5898,
        //            Benchmark = "FIXED",
        //            Cap = 0,
        //            Floor = 0,
        //            IntRate = 5.25,
        //            SpreadIntRate = 0,
        //            Agency = "INT",
        //            ExternalRating = "AAA",

        //            AccOpenDate = new DateTimeOffset(new DateTime(2025, 8, 15, 00, 00, 00, DateTimeKind.Utc)).ToUnixTimeSeconds(),
        //            NextReprDate = new DateTimeOffset(new DateTime(2025, 8, 15, 00, 00, 00, DateTimeKind.Utc)).ToUnixTimeSeconds(),
        //            MatDate = new DateTimeOffset(new DateTime(2025, 8, 15, 00, 00, 00, DateTimeKind.Utc)).ToUnixTimeSeconds(),
        //            ReprFreq = "",
        //        };

        //        DateTime startDate = new DateTime(2024, 03, 31);
        //        for (int i = 0; i < cashflowCount; i++)
        //        {
        //            double principal = GenerateRandomDecimal(rnd, 1_000_000.0, 10_000_000.0, 9);
        //            double interest = GenerateRandomDecimal(rnd, 50_000.0, 500_000.0, 9);
        //            DateTime cfDate = startDate.AddMonths(i);

        //            account.Cashflow.Add(new Cashflow
        //            {
        //                Principal = principal,
        //                Interest = interest,
        //                Cfdate = new DateTimeOffset(cfDate).ToUnixTimeSeconds(),
        //            });
        //        }

        //        try
        //        {
        //            account.WriteDelimitedTo(fs);
        //            Console.WriteLine("Record written successfully.");
        //        }
        //        catch (Exception ex)
        //        {
        //            Console.Error.WriteLine($"Error writing account {account.AccNum}: {ex.Message}");
        //            throw;
        //        }

        //        Console.ForegroundColor = ConsoleColor.Green;
        //        Console.WriteLine($"Successfully generated 1 account with {cashflowCount} cashflows");
        //        Console.ResetColor();

        //        await fs.FlushAsync();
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

        // Generate a random 12-digit account number

        private static double GenerateRandomDecimal(
            Random rnd,
            double min,
            double max,
            int decimalPlaces
        )
        {
            double sample = rnd.NextDouble();
            double value = min + sample * (max - min);
            return Math.Round(value, decimalPlaces);
        }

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

        private static async Task GenerateMatAccountsAsync(string filePath)
        {
            const int cashflowCount = 100;
            var rnd = new Random();

            static string GenerateAccountNumber(Random rnd, int length = 12) =>
                string.Concat(Enumerable.Range(0, length).Select(_ => rnd.Next(0, 10)));

            static IEnumerable<Cashflow> GenerateCashflows(
                Random rnd,
                int count,
                DateTime startDate
            )
            {
                for (int i = 0; i < count; i++)
                {
                    yield return new Cashflow
                    {
                        Principal = GenerateRandomDecimal(rnd, 1_000_000.0, 10_000_000.0, 9),
                        Interest = GenerateRandomDecimal(rnd, 50_000.0, 500_000.0, 9),
                        Cfdate = new DateTimeOffset(startDate.AddMonths(i)).ToUnixTimeSeconds(),
                    };
                }
            }

            await using var fs = new FileStream(
                filePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                WriteBufferSize,
                useAsync: true
            );

            var refDate = new DateTimeOffset(
                new DateTime(2025, 8, 15, 0, 0, 0, DateTimeKind.Utc)
            ).ToUnixTimeSeconds();

            var account = new Account
            {
                AccNum = GenerateAccountNumber(rnd),
                CcyCd = "AED",
                LLGID = 5898,
                Benchmark = "FIXED",
                Cap = 0,
                Floor = 0,
                IntRate = 5.25,
                SpreadIntRate = 0,
                Agency = "INT",
                ExternalRating = "AAA",
                AccOpenDate = refDate,
                NextReprDate = refDate,
                MatDate = refDate,
                ReprFreq = "",
            };
            account.Cashflow.AddRange(
                GenerateCashflows(rnd, cashflowCount, new DateTime(2024, 3, 31))
            );

            try
            {
                account.WriteDelimitedTo(fs);
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(
                    $"✅ Successfully generated account {account.AccNum} with {cashflowCount} cashflows"
                );
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"❌ Error writing account {account.AccNum}: {ex.Message}");
                throw;
            }
            finally
            {
                await fs.FlushAsync();
                Console.WriteLine(
                    $"Writing completed in {StopMetric("Write").TotalMilliseconds} ms"
                );
            }
        }
    }
}
