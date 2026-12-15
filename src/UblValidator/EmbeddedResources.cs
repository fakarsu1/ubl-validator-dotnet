using System.Reflection;

namespace UblValidator;

/// <summary>
/// Files embedded in this assembly, addressed by URIs under <see cref="BaseUri"/> so that relative references
/// between them (Schematron includes, XSD imports) resolve without touching the file system or the network.
/// </summary>
internal static class EmbeddedResources
{
    public static readonly Uri BaseUri = new("embedded://ublvalidator/");

    private static readonly Assembly Assembly = typeof(EmbeddedResources).Assembly;

    // Resource names are built from paths at compile time; a Windows build would use backslashes.
    private static readonly Dictionary<string, string> Names = Assembly
        .GetManifestResourceNames()
        .ToDictionary(n => n.Replace('\\', '/'), n => n, StringComparer.Ordinal);

    public static Uri UriOf(string path) => new(BaseUri, path);

    public static bool IsEmbedded(Uri uri) =>
        uri.IsAbsoluteUri && uri.Scheme == BaseUri.Scheme && uri.Host == BaseUri.Host;

    public static Stream Open(string path) =>
        Names.TryGetValue(path, out var name) && Assembly.GetManifestResourceStream(name) is { } stream
            ? stream
            : throw new InvalidOperationException($"Embedded resource '{path}' is missing from the assembly.");

    public static Stream Open(Uri uri) => Open(Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')));
}
