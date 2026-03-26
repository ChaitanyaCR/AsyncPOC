using Google.Protobuf;
using System.Collections.Concurrent;
using System.Diagnostics;
using Google.Protobuf.WellKnownTypes;

namespace AsyncPOC
{
    public static class BinaryAccountProcessor2
    {
        private const int WriteBufferSize = 256 * 1024; // 256KB

        private static readonly ConcurrentDictionary<string, Stopwatch> _performanceMetrics = new();

        private static int NumberOfProcessorTasks => Environment.ProcessorCount;

        public static async Task SampleGenerator(string[] args)
        {
            GenerateSingleAccountWithCashflowsAsync("/home/chaitanya/IRRBBFiles/sample_bulk_input.cf");
        }

        private static async Task GenerateSingleAccountWithCashflowsAsync(string filePath)
        {
            const int CashflowsPerAccount = 35_000;
            const int recordCount = 1_000_000;

            try
            {
                StartMetric("qwerty");
                await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, WriteBufferSize, useAsync: false);

                var account = new Account
                {
                    AccNum = "994000011743",
                    CcyCd = "AED",
                    LLGID = 1301,
                    Benchmark = "",
                    Cap = 0,
                    Floor = 0,
                    IntRate = 2,
                    SpreadIntRate = 0,
                    Agency = "0",
                    ExternalRating = "2"
                };

                account.Cashflow.Add(new Cashflow { Principal = 352.4071786301365, Interest = 4840.632821369863, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 3, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 19.169041782878594, Interest = 5173.870958217121, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 4, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 186.09961570478845, Interest = 5006.9403842952115, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 5, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 19.51771731066583, Interest = 5173.522282689334, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 6, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 186.43761680015632, Interest = 5006.602383199844, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 7, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 19.86755924805948, Interest = 5173.1724407519405, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 8, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 19.9013068829463, Interest = 5173.138693117054, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 9, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 186.80946307346858, Interest = 5006.230536926531, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 10, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 20.25243202643378, Interest = 5172.787567973566, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 11, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.Cashflow.Add(new Cashflow { Principal = 187.14983879144074, Interest = 5005.890161208559, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 12, 27, 0, 0, 0, DateTimeKind.Utc)) });

                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 3, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 4, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 5, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 6, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 7, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 8, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 9, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 10, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 11, 27, 0, 0, 0, DateTimeKind.Utc)) });
                account.SpreadCashflow.Add(new Cashflow { Principal = 0.0, Interest = 0.0, Cfdate = Timestamp.FromDateTime(new DateTime(2024, 12, 27, 0, 0, 0, DateTimeKind.Utc)) });

                try
                {
                    for (int i = 1; i <= recordCount; i++)
                    {
                        account.AccNum = account.AccNum.Substring(0, 10) + i;
                        account.WriteDelimitedTo(fs);
                        if (i % 10000 == 0)
                            Console.Write($"\rRecords processed: {i}");
                    }
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"Error writing account {account.AccNum}: {ex.Message}");
                    throw;
                }

                await fs.FlushAsync();
                Console.WriteLine($"\nWriting completed in {StopMetric("qwerty").TotalMilliseconds} ms");
                Console.WriteLine($"Successfully generated one account with {CashflowsPerAccount} cashflows to {filePath}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error generating sample file: {ex.Message}");
                throw;
            }
            finally
            {
                Console.WriteLine("Writing completed in " + StopMetric("Write").TotalMilliseconds + "ms");
            }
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
    }

    public static class DateTimeExtensions
    {
        public static Google.Protobuf.WellKnownTypes.Timestamp ToTimestampUtc(this DateTime dateTime)
        {
            return Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));
        }
    }
}