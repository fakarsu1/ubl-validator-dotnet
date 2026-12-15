// Checks that the embedded GİB files are byte-identical to GİB's official downloads.
//
//   dotnet run scripts/verify-gib-rules.cs
//
// Downloads every source in src/UblValidator/RuleSets/Gib/manifest.json and compares each listed file's
// SHA-256 with the manifest and with the copy in the repository. Exit code 1 on any difference: either a
// copy was edited, or GİB published new files and the rule set needs an update.
// Only CI and maintainers run this; the library itself never goes online.

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

var root = Path.Combine(Directory.GetCurrentDirectory(), "src", "UblValidator", "RuleSets", "Gib");
using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "manifest.json")));
using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
// GİB's server stalls requests that carry no User-Agent.
http.DefaultRequestHeaders.UserAgent.ParseAdd("ubl-validator-dotnet-ci");

var problems = 0;
foreach (var source in manifest.RootElement.GetProperty("sources").EnumerateArray())
{
    var url = source.GetProperty("url").GetString()!;
    Console.WriteLine($"Downloading {url}");
    using var zip = new ZipArchive(new MemoryStream(await http.GetByteArrayAsync(url)));
    foreach (var file in source.GetProperty("files").EnumerateArray())
    {
        var path = file.GetProperty("path").GetString()!;
        var expected = file.GetProperty("sha256").GetString()!;
        var entry = zip.GetEntry(file.GetProperty("entry").GetString()!);
        var official = entry is null ? "missing" : Hash(entry.Open());
        var local = Hash(File.OpenRead(Path.Combine(root, path)));
        if (official != expected || local != expected)
        {
            problems++;
            Console.WriteLine($"  DIFFERENT {path}: manifest {expected[..12]}, official {official[..Math.Min(12, official.Length)]}, repository {local[..12]}");
        }
    }
}

Console.WriteLine(problems == 0 ? "All embedded GİB files match the official downloads." : $"{problems} file(s) differ.");
return problems == 0 ? 0 : 1;

static string Hash(Stream stream)
{
    using (stream)
    {
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
