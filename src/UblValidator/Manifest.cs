using System.Text.Json;

namespace UblValidator;

/// <summary>Where a rule set's files came from. Only the version is used at run time; the rest is for review and CI.</summary>
internal sealed record Manifest(string Version)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static Manifest Load(string embeddedPath)
    {
        using var stream = EmbeddedResources.Open(embeddedPath);
        return JsonSerializer.Deserialize<Manifest>(stream, Options)
            ?? throw new InvalidOperationException($"Embedded manifest '{embeddedPath}' is empty.");
    }
}
