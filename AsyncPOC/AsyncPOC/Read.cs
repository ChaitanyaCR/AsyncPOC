// using System.Diagnostics;
// using Google.Protobuf;
//
// namespace AsyncPOC;
//
// public class Read
// {
//     public static async Task Main(string[] args)
//     {
//         await using var writerFs = new FileStream("/home/chaitanya/Downloads/sample/CFOutput2.cf", FileMode.Create, FileAccess.Write, FileShare.None, 1024*128, useAsync: true);
//         
//         await using var fs = new FileStream("/home/chaitanya/Downloads/sample/CFOutput.cf", FileMode.Open, FileAccess.Read, FileShare.Read, 1024*128, useAsync: true);
//         var sw = new Stopwatch();
//         while (fs.Position < fs.Length)
//         {
//             
//             var accountData = Account.Parser.ParseDelimitedFrom(fs);
//             if (accountData == null)
//                 break;
//             accountData.WriteDelimitedTo(writerFs);
//         }
//         sw.Stop();
//         Console.WriteLine($"Read in {sw.ElapsedMilliseconds}ms");
//         sw.Restart();
//     }
// }