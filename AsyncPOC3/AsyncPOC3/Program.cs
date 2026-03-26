using System.Diagnostics;

string inputFilePath = "/home/chaitanya/IRRBBFiles/sample_bulk_input.cf";
int readBufferSize = 2 * 1024 * 1024; // 2MB buffer
long accountsProcessed = 0;
var sw = new Stopwatch();
var intervalSw = new Stopwatch();
sw.Start();
intervalSw.Start();

await using var fs = new FileStream(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.Read, readBufferSize, useAsync: true);
using var bufferedStream = new BufferedStream(fs, readBufferSize);
long fileLength = fs.Length;

const int chunkSize = 1000; // Process in chunks of 1000
int currentChunk = 0;

while (fs.Position < fileLength)
{
    var accountData = Account.Parser.ParseDelimitedFrom(bufferedStream);
    if (accountData == null)
        break;

    accountsProcessed++;
    currentChunk++;
    
    // Process in chunks with async yields
    if (currentChunk >= chunkSize)
    {
        currentChunk = 0;
        await Task.Yield();
    }
    
    if (accountsProcessed % 10000 == 0)
    {
        var intervalTime = intervalSw.Elapsed.TotalSeconds;
        Console.WriteLine($"  Read {accountsProcessed:N0} accounts in {sw.Elapsed.TotalSeconds:F2} seconds total, last 10k in {intervalTime:F2} seconds");
        intervalSw.Restart();
    }
}