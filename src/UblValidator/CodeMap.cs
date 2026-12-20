using System.Text.Json;

namespace UblValidator;

/// <summary>
/// Stable issue codes of a rule set, keyed by <see cref="Fingerprint"/>. The file only ever grows: a code is never
/// removed, changed or given to another fingerprint (see CONTRIBUTING.md).
/// </summary>
internal sealed class CodeMap
{
    public static readonly CodeMap Empty = new([]);

    /// <summary>
    /// For rule sets whose publisher gives each rule an id (EN 16931: <c>BR-01</c>): the code is that id.
    /// </summary>
    public static readonly CodeMap SourceRuleIds = new([], useSourceRuleIds: true);

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private readonly Dictionary<string, string> _codes;
    private readonly bool _useSourceRuleIds;

    public CodeMap(IReadOnlyList<CodeEntry> entries, bool useSourceRuleIds = false)
    {
        Entries = entries;
        _codes = entries.ToDictionary(e => e.Fingerprint, e => e.Code, StringComparer.Ordinal);
        _useSourceRuleIds = useSourceRuleIds;
    }

    public IReadOnlyList<CodeEntry> Entries { get; }

    public string? Find(string fingerprint, string? sourceRuleId = null) =>
        _useSourceRuleIds ? sourceRuleId : _codes.GetValueOrDefault(fingerprint);

    public static CodeMap LoadEmbedded(string path)
    {
        using var stream = EmbeddedResources.Open(path);
        var file = JsonSerializer.Deserialize<CodeFile>(stream, Options)
            ?? throw new InvalidOperationException($"Embedded code file '{path}' is empty.");
        return new CodeMap(file.Codes);
    }

    internal sealed record CodeFile(IReadOnlyList<CodeEntry> Codes);
}

/// <summary>One code. <paramref name="Retired"/> marks a rule that no longer exists in the current rule files.</summary>
internal sealed record CodeEntry(string Code, string Fingerprint, string Context, string Test, bool Retired = false);
