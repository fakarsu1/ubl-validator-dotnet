// Fails when a pull request changes or removes an existing issue code.
//
//   dotnet run scripts/check-codes-append-only.cs <base codes.json> <changed codes.json>
//
// Allowed: new entries, and marking an entry retired. Anything else breaks applications that rely on a code
// meaning one rule forever. Moving a code to a new fingerprint on purpose needs a maintainer to override this
// check, with the reason in the pull request.

using System.Text.Json;

var before = Load(args[0]);
var after = Load(args[1]).ToDictionary(e => e.Code);

var problems = 0;
foreach (var entry in before)
{
    if (!after.TryGetValue(entry.Code, out var now))
    {
        Console.WriteLine($"{entry.Code} was removed.");
        problems++;
    }
    else if (now.Fingerprint != entry.Fingerprint)
    {
        Console.WriteLine($"{entry.Code} moved from fingerprint {entry.Fingerprint} to {now.Fingerprint}.");
        problems++;
    }
    else if (entry.Retired && !now.Retired)
    {
        Console.WriteLine($"{entry.Code} was un-retired; the rule came back, which is fine only if its meaning is unchanged.");
    }
}

Console.WriteLine(problems == 0 ? "Codes are append-only." : $"{problems} code(s) changed.");
return problems == 0 ? 0 : 1;

static List<Entry> Load(string path)
{
    using var document = JsonDocument.Parse(File.ReadAllText(path));
    return [.. document.RootElement.GetProperty("codes").EnumerateArray().Select(e => new Entry(
        e.GetProperty("code").GetString()!,
        e.GetProperty("fingerprint").GetString()!,
        e.TryGetProperty("retired", out var retired) && retired.GetBoolean()))];
}

internal sealed record Entry(string Code, string Fingerprint, bool Retired);
