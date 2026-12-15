using System.Xml;
using System.Xml.Schema;

namespace UblValidator.Xsd;

/// <summary>A compiled, read-only set of XML Schemas. Thread-safe once compiled.</summary>
internal sealed class SchemaSet
{
    private readonly XmlSchemaSet _schemas;
    private readonly HashSet<string> _namespaces;

    private SchemaSet(XmlSchemaSet schemas, IEnumerable<string> rootNamespaces)
    {
        _schemas = schemas;
        _namespaces = [.. rootNamespaces];
    }

    /// <param name="preload">
    /// Schemas to load before the others because they need DTD processing, which imports do not get: the W3C
    /// xmldsig schema declares entities in an internal DTD subset. Parsing DTDs is safe here because these are
    /// our own embedded files and the resolver refuses anything else; documents are never parsed this way.
    /// </param>
    /// <param name="paths">Schemas for the root elements this set validates.</param>
    public static SchemaSet LoadEmbedded(IEnumerable<string> preload, params string[] paths)
    {
        var resolver = new EmbeddedOnlyResolver();
        var set = new XmlSchemaSet { XmlResolver = resolver };
        foreach (var path in preload)
        {
            Add(set, path, resolver);
        }

        var namespaces = new List<string>();
        foreach (var path in paths)
        {
            namespaces.Add(Add(set, path, resolver).TargetNamespace ?? string.Empty);
        }

        set.Compile();
        return new SchemaSet(set, namespaces);
    }

    private static XmlSchema Add(XmlSchemaSet set, string path, EmbeddedOnlyResolver resolver)
    {
        using var stream = EmbeddedResources.Open(path);
        var settings = new XmlReaderSettings { XmlResolver = resolver, DtdProcessing = DtdProcessing.Parse };
        using var reader = XmlReader.Create(stream, settings, EmbeddedResources.UriOf(path).AbsoluteUri);
        return set.Add(null, reader) ?? throw new InvalidOperationException($"Could not load schema '{path}'.");
    }

    /// <summary>Whether the set has a schema for documents whose root element is in this namespace.</summary>
    public bool Covers(string rootNamespace) => _namespaces.Contains(rootNamespace);

    public IReadOnlyList<ValidationIssue> Validate(Stream document, CancellationToken cancellationToken)
    {
        var issues = new List<ValidationIssue>();
        var settings = SecureXml.Settings();
        settings.ValidationType = ValidationType.Schema;
        settings.Schemas = _schemas;
        settings.ValidationEventHandler += (_, e) => issues.Add(new ValidationIssue
        {
            Source = IssueSource.Schema,
            Severity = e.Severity == XmlSeverityType.Error ? IssueSeverity.Error : IssueSeverity.Warning,
            Message = e.Message,
            LineNumber = e.Exception?.LineNumber,
            LinePosition = e.Exception?.LinePosition,
        });

        using var reader = XmlReader.Create(document, settings);
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        return issues;
    }

    /// <summary>Lets schemas import each other from the embedded files and refuses everything else.</summary>
    private sealed class EmbeddedOnlyResolver : System.Xml.XmlResolver
    {
        public override object GetEntity(Uri absoluteUri, string? role, Type? ofObjectToReturn) =>
            EmbeddedResources.IsEmbedded(absoluteUri)
                ? EmbeddedResources.Open(absoluteUri)
                : throw new XmlException($"Refusing to load '{absoluteUri}': only embedded schemas are allowed.");
    }
}
