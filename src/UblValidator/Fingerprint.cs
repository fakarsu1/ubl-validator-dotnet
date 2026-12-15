using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace UblValidator;

/// <summary>
/// Identifies a Schematron assertion by what it checks: the rule context and the assertion test, with whitespace
/// normalised. The message is deliberately left out so that a reworded message keeps its code.
/// </summary>
internal static partial class Fingerprint
{
    public static string Compute(string context, string test)
    {
        var text = Normalize(context) + "\n" + Normalize(test);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexStringLower(hash, 0, 8);
    }

    private static string Normalize(string value) => Whitespace().Replace(value, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
