using Xunit;

namespace UblValidator.Tests;

public class CodeRegistryTests
{
    private static readonly CodeMap Codes = RuleSet.GibEFatura.Codes;

    [Fact]
    public void Every_GIB_assertion_has_a_code()
    {
        var missing = RuleSet.GibEFatura.Schematron.Assertions
            .Where(a => Codes.Find(Fingerprint.Compute(a.Context, a.Test)) is null)
            .Select(a => $"{a.Context} :: {a.Test}")
            .ToList();

        Assert.True(missing.Count == 0, "Run `dotnet run --project tools/CodeRegistry`. Unmapped:\n" + string.Join("\n", missing));
    }

    [Fact]
    public void Codes_and_fingerprints_are_unique()
    {
        Assert.Equal(Codes.Entries.Count, Codes.Entries.Select(e => e.Code).Distinct().Count());
        Assert.Equal(Codes.Entries.Count, Codes.Entries.Select(e => e.Fingerprint).Distinct().Count());
        Assert.All(Codes.Entries, e => Assert.Matches("^TR-UBL-[0-9]{4}$", e.Code));
    }

    [Fact]
    public void Stored_fingerprints_match_their_context_and_test()
    {
        Assert.All(Codes.Entries, e => Assert.Equal(e.Fingerprint, Fingerprint.Compute(e.Context, e.Test)));
    }

    [Fact]
    public void Fingerprint_ignores_whitespace_layout()
    {
        Assert.Equal(
            Fingerprint.Compute("cac:Party", "count(cbc:ID) = 1"),
            Fingerprint.Compute("  cac:Party\n", "count(cbc:ID)\n\t= 1"));
    }
}
