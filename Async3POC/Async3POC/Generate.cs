using Google.Protobuf;
using ProtobufProcessor.Contracts;

namespace ProtobufProcessor;

public partial class Generate
{
    public static async Task GenerateAccountFileAsync(
        string outputFile,
        int accountCount = 1_000_000
    )
    {
        Console.WriteLine($"Generating account file with {accountCount:N0} accounts...");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        const int bufferSize = 1024 * 1024;

        await using var outputStream = new FileStream(
            outputFile,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize
        );

        var random = new Random(42); // Fixed seed for reproducible data

        // Sample data arrays for realistic financial data
        var currencies = new[]
        {
            "USD",
            "EUR",
            "GBP",
            "JPY",
            "CAD",
            "AUD",
            "CHF",
            "SEK",
            "NOK",
            "DKK",
        };
        var benchmarks = new[]
        {
            "LIBOR",
            "EURIBOR",
            "SOFR",
            "SONIA",
            "TIBOR",
            "CDOR",
            "BBSW",
            "STIBOR",
            "NIBOR",
            "CIBOR",
        };
        var agencies = new[] { "Moody's", "S&P", "Fitch", "DBRS", "JCR", "R&I" };
        var ratings = new[]
        {
            "AAA",
            "AA+",
            "AA",
            "AA-",
            "A+",
            "A",
            "A-",
            "BBB+",
            "BBB",
            "BBB-",
            "BB+",
            "BB",
            "BB-",
            "B+",
            "B",
            "B-",
        };
        var frequencies = new[] { "M", "Q", "S", "A" }; // Monthly, Quarterly, Semi-annual, Annual

        // Date helpers
        var baseDate = new DateTime(2020, 1, 1);
        var currentDate = DateTime.Now;

        const int batchSize = 5000; // Smaller batches for larger objects
        var batch = new List<Account>(batchSize);

        for (var i = 0; i < accountCount; i++)
        {
            var account = GenerateRandomAccount(
                random,
                currencies,
                benchmarks,
                agencies,
                ratings,
                frequencies,
                baseDate,
                currentDate,
                i + 1
            );
            batch.Add(account);

            // Write batch when full
            if (batch.Count >= batchSize)
            {
                await WriteAccountBatchAsync(outputStream, batch);
                batch.Clear();

                // Progress reporting
                if ((i + 1) % 50000 == 0)
                {
                    Console.WriteLine($"Generated {i + 1:N0} accounts...");
                }
            }
        }

        // Write remaining accounts
        if (batch.Count > 0)
        {
            await WriteAccountBatchAsync(outputStream, batch);
        }

        await outputStream.FlushAsync();

        stopwatch.Stop();
        Console.WriteLine(
            $"Generated {accountCount:N0} accounts in {stopwatch.ElapsedMilliseconds:N0}ms"
        );
        Console.WriteLine($"File size: {new FileInfo(outputFile).Length / 1024 / 1024:N0} MB");
    }

    static Account GenerateRandomAccount(
        Random random,
        string[] currencies,
        string[] benchmarks,
        string[] agencies,
        string[] ratings,
        string[] frequencies,
        DateTime baseDate,
        DateTime currentDate,
        int accountId
    )
    {
        var account = new Account
        {
            AccNum = $"ACC{accountId:D10}",
            CcyCd = currencies[random.Next(currencies.Length)],
            LLGID = random.Next(1, 1000),
            Benchmark = benchmarks[random.Next(benchmarks.Length)],
            Cap = Math.Round(random.NextDouble() * 10 + 2, 4), // 2-12% cap
            Floor = Math.Round(random.NextDouble() * 2, 4), // 0-2% floor
            IntRate = Math.Round(random.NextDouble() * 8 + 1, 4), // 1-9% interest rate
            SpreadIntRate = Math.Round((random.NextDouble() - 0.5) * 2, 4), // -1% to 1% spread
            Agency = agencies[random.Next(agencies.Length)],
            ExternalRating = ratings[random.Next(ratings.Length)],
            ReprFreq = frequencies[random.Next(frequencies.Length)],
        };

        // Generate realistic dates
        var openDate = baseDate.AddDays(random.Next(0, (currentDate - baseDate).Days));
        var maturityYears = random.Next(1, 31); // 1-30 years
        var matDate = openDate.AddYears(maturityYears);
        var nextReprDate = GetNextReprDate(openDate, account.ReprFreq, random);

        account.AccOpenDate = ((DateTimeOffset)openDate).ToUnixTimeSeconds();
        account.MatDate = ((DateTimeOffset)matDate).ToUnixTimeSeconds();
        account.NextReprDate = ((DateTimeOffset)nextReprDate).ToUnixTimeSeconds();

        // Generate cashflows (interest and principal payments)
        GenerateCashflows(account, openDate, matDate, account.IntRate, random);

        // Generate spread cashflows (typically smaller amounts)
        GenerateSpreadCashflows(account, openDate, matDate, account.SpreadIntRate, random);

        return account;
    }

    static void GenerateCashflows(
        Account account,
        DateTime startDate,
        DateTime matDate,
        double intRate,
        Random random
    )
    {
        var current = startDate;
        var principal = 100000 + random.NextDouble() * 900000; // $100K - $1M principal
        var monthlyRate = intRate / 12 / 100;
        var totalMonths = (matDate.Year - startDate.Year) * 12 + (matDate.Month - startDate.Month);

        // Generate monthly payments (simplified amortization)
        for (int month = 1; month <= totalMonths; month++)
        {
            current = startDate.AddMonths(month);
            if (current > matDate)
                break;

            var remainingBalance = principal * (1 - (double)month / totalMonths);
            var interestPayment = Math.Round(remainingBalance * monthlyRate, 2);
            var principalPayment =
                month == totalMonths ? remainingBalance : Math.Round(principal / totalMonths, 2);

            account.Cashflow.Add(
                new Cashflow
                {
                    Interest = interestPayment,
                    Principal = principalPayment,
                    Cfdate = ((DateTimeOffset)current).ToUnixTimeSeconds(),
                }
            );
        }
    }

    static void GenerateSpreadCashflows(
        Account account,
        DateTime startDate,
        DateTime matDate,
        double spreadRate,
        Random random
    )
    {
        // Generate quarterly spread payments
        var current = startDate;
        var spreadAmount = Math.Abs(spreadRate) * 1000; // Convert to dollar amount

        while (current < matDate)
        {
            current = current.AddMonths(3); // Quarterly
            if (current > matDate)
                break;

            var variance = (random.NextDouble() - 0.5) * 0.2; // ±10% variance
            var payment = Math.Round(spreadAmount * (1 + variance), 2);

            account.SpreadCashflow.Add(
                new Cashflow
                {
                    Interest = spreadRate >= 0 ? payment : 0,
                    Principal = spreadRate < 0 ? Math.Abs(payment) : 0,
                    Cfdate = ((DateTimeOffset)current).ToUnixTimeSeconds(),
                }
            );
        }
    }

    static DateTime GetNextReprDate(DateTime openDate, string reprFreq, Random random)
    {
        return reprFreq switch
        {
            "M" => openDate.AddMonths(1 + random.Next(0, 2)), // 1-2 months
            "Q" => openDate.AddMonths(3 + random.Next(0, 1)), // 3-4 months
            "S" => openDate.AddMonths(6 + random.Next(0, 1)), // 6-7 months
            "A" => openDate.AddYears(1).AddDays(random.Next(-30, 31)), // ~1 year ±30 days
            _ => openDate.AddMonths(6),
        };
    }

    static async Task WriteAccountBatchAsync(Stream outputStream, List<Account> batch)
    {
        foreach (var account in batch)
        {
            var messageBytes = account.ToByteArray();
            await Program.WriteVarintAsync(outputStream, (uint)messageBytes.Length);
            await outputStream.WriteAsync(messageBytes);
        }
    }
}
