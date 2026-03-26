using System.Diagnostics;
using Google.Protobuf;

namespace AsyncPOC
{
    public class CashflowFileGenerator
    {
        private const int WriteBufferSize = 256 * 1024; // 256KB

        public static async Task Main(string[] args)
        {
            await GenerateMatAccountsAsync("/home/chaitanya/IRRBBFiles/input.cf");
        }

        private static async Task GenerateMatAccountsAsync(string filePath)
        {
            Stopwatch sw = Stopwatch.StartNew();
            sw.Start();

            const int cashflowCount = 100;
            const int accountCount = 100_000;

            var rnd = new Random();

            await using var fs = new FileStream(
                filePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                WriteBufferSize,
                useAsync: true
            );

            long refDate = new DateTimeOffset(
                new DateTime(2025, 8, 15, 0, 0, 0, DateTimeKind.Utc)
            ).ToUnixTimeSeconds();

            DateTime startDate = new(2024, 3, 31);

            for (int a = 0; a < accountCount; a++)
            {
                var b = a + 1;
                var account = new Account
                {
                    // AccNum = GenerateAccountNumber(rnd),
                    AccNum = "Acc" + b,
                    CcyCd = "AED",
                    LLGID = 1606,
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

                for (int i = 0; i < cashflowCount; i++)
                {
                    var cashflow = new Cashflow
                    {
                        Principal = GenerateAmount(rnd, 1_000_000.0, 10_000_000.0, 2),
                        Interest = GenerateAmount(rnd, 50_000.0, 500_000.0, 2),
                        Cfdate = new DateTimeOffset(startDate.AddMonths(i)).ToUnixTimeSeconds(),
                    };

                    account.Cashflow.Add(cashflow);
                }

                try
                {
                    account.WriteDelimitedTo(fs);
                    Console.Write($"\rAccounts written: {a + 1:N0}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\nFailed at account {account.AccNum}: {ex.Message}");
                    throw;
                }
            }

            sw.Stop();
            Console.WriteLine(
                $"\nFinished writing {accountCount:N0} accounts in {sw.ElapsedMilliseconds}ms"
            );

            static double GenerateAmount(Random rnd, double min, double max, int decimalPlaces)
            {
                double value = rnd.NextDouble() * (max - min) + min;
                return Math.Round(value, decimalPlaces);
            }

            static string GenerateAccountNumber(Random rnd, int length = 12)
            {
                string number = "";
                for (int i = 0; i < length; i++)
                {
                    number += rnd.Next(0, 10);
                }
                return number;
            }
        }
    }
}
