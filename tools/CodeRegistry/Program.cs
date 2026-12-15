// Updates src/UblValidator/RuleSets/Gib/codes.json after the GİB rule files change.
//
//   dotnet run --project tools/CodeRegistry
//
// The file only grows. New assertions get the next free code; assertions that no longer exist are marked
// retired. An existing code is never renumbered, removed or moved to another fingerprint. A rule whose
// condition changed therefore gets a new code; if a reviewer decides the meaning is unchanged, they may move
// the new fingerprint onto the old code by hand, with the reason in the pull request.

using System.Text.Encodings.Web;
using System.Text.Json;
using UblValidator;

const string Prefix = "TR-UBL-";
var path = Path.Combine(FindRepositoryRoot(), "src", "UblValidator", "RuleSets", "Gib", "codes.json");

var existing = RuleSet.GibEFatura.Codes.Entries.ToList();
var current = RuleSet.GibEFatura.Schematron.Assertions
    .Select(a => (Fingerprint: Fingerprint.Compute(a.Context, a.Test), a.Context, a.Test))
    .DistinctBy(a => a.Fingerprint)
    .ToList();
var currentFingerprints = current.Select(a => a.Fingerprint).ToHashSet(StringComparer.Ordinal);
var known = existing.Select(e => e.Fingerprint).ToHashSet(StringComparer.Ordinal);

var next = existing.Count == 0 ? 1 : existing.Max(e => int.Parse(e.Code[Prefix.Length..], System.Globalization.CultureInfo.InvariantCulture)) + 1;
var updated = existing
    .Select(e => e with { Retired = !currentFingerprints.Contains(e.Fingerprint) })
    .ToList();
var added = 0;
foreach (var assertion in current.Where(a => !known.Contains(a.Fingerprint)))
{
    updated.Add(new CodeEntry($"{Prefix}{next++:D4}", assertion.Fingerprint, assertion.Context, assertion.Test));
    added++;
}

var options = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};
var json = JsonSerializer.Serialize(
    new { codes = updated.Select(e => new { e.Code, e.Fingerprint, e.Context, e.Test, retired = e.Retired ? true : (bool?)null }) },
    options);
File.WriteAllText(path, json + "\n");

var retired = updated.Count(e => e.Retired) - existing.Count(e => e.Retired);
Console.WriteLine($"{path}: {added} added, {retired} newly retired, {updated.Count} total.");
Console.WriteLine("Rebuild before validating: the code file is embedded in the assembly.");

static string FindRepositoryRoot()
{
    for (var dir = new DirectoryInfo(Environment.CurrentDirectory); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "UblValidator.slnx")))
        {
            return dir.FullName;
        }
    }

    throw new InvalidOperationException("Run from inside the repository.");
}
