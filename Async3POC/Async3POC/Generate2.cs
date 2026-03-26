using System.Diagnostics;
using Google.Protobuf;
using ProtobufProcessor.Contracts;

namespace ProtobufProcessor;

public partial class Generate
{
    public static async Task GenerateAccountFileAsync2(
        string outputFile,
        int accountCount = 1_000_000
    )
    {
        Console.WriteLine($"Generating account file with {accountCount:N0} accounts...");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        const int bufferSize = 1024;

        await using var outputStream = new FileStream(
            outputFile,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize
        );

        // const int batchSize = 5000; // Smaller batches for larger objects
        // var batch = new List<Account>(batchSize);

        for (var i = 0; i < accountCount; i++)
        {
            var account = GenerateRandomAccount();

            account.WriteDelimitedTo(outputStream);
            Console.Write($"\rAccounts written: {i + 1:N0}");

            // batch.Add(account);

            // Write batch when full
            // if (batch.Count >= batchSize)
            // {
            //     WriteAccountBatchAsync2(outputStream, batch);
            //     batch.Clear();
            //
            //     // Progress reporting
            //     if ((i + 1) % 50000 == 0)
            //     {
            //         Console.WriteLine($"Generated {i + 1:N0} accounts...");
            //     }
            // }
        }

        // Write remaining accounts
        // if (batch.Count > 0)
        // {
        //     WriteAccountBatchAsync2(outputStream, batch);
        // }

        await outputStream.FlushAsync();

        stopwatch.Stop();
        Console.WriteLine();
        Console.WriteLine(
            $"Generated {accountCount:N0} accounts in {stopwatch.ElapsedMilliseconds:N0}ms"
        );
        Console.WriteLine($"File size: {new FileInfo(outputFile).Length / 1024 / 1024:N0} MB");
    }

    static void WriteAccountBatchAsync2(Stream outputStream, List<Account> batch)
    {
        foreach (var account in batch)
        {
            account.WriteDelimitedTo(outputStream);
        }
    }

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

    static Account GenerateRandomAccount()
    {
        Stopwatch sw = Stopwatch.StartNew();
        sw.Start();

        const int cashflowCount = 100;

        var rnd = new Random();

        long refDate = new DateTimeOffset(
            new DateTime(2025, 8, 15, 0, 0, 0, DateTimeKind.Utc)
        ).ToUnixTimeSeconds();

        DateTime startDate = new(2024, 3, 31);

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

        return account;
    }
}
