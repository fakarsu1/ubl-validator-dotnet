using System.Xml;
using System.Xml.Linq;
using Saxon.Api;

namespace UblValidator.Schematron;

/// <summary>
/// Runs ISO Schematron with SaxonCS-HE: the schema is turned into XSLT by the embedded SchXslt2 transpiler,
/// compiled once, and applied to each document to produce an SVRL report.
/// </summary>
internal sealed class SaxonSchematronEngine : ISchematronEngine
{
    public static readonly SaxonSchematronEngine Instance = new();

    private static readonly XNamespace Sch = "http://purl.oclc.org/dsdl/schematron";
    private static readonly XNamespace Svrl = "http://purl.oclc.org/dsdl/svrl";

    private readonly Processor _processor;
    private readonly Lazy<XsltExecutable> _transpiler;

    private SaxonSchematronEngine()
    {
        _processor = new Processor(false);
        _processor.SetResourceResolver(Resolve, false);
        _transpiler = new Lazy<XsltExecutable>(() =>
        {
            const string path = "Schematron/SchXslt2/transpile.xsl";
            using var stream = EmbeddedResources.Open(path);
            return _processor.NewXsltCompiler().Compile(stream, EmbeddedResources.UriOf(path));
        });
    }

    public ICompiledSchematron Compile(SchematronSource source)
    {
        var schema = LoadSchema(source);

        var transpiler = _transpiler.Value.Load30();
        transpiler.XmlDocumentResolver = Resolve;
        // By default SchXslt2 writes a rule's run-time error into the report, where it would be easy to miss and the
        // document could look valid. Let it throw instead: a rule that cannot run is a broken rule set.
        transpiler.SetStylesheetParameters(new Dictionary<QName, XdmValue>
        {
            [new QName("http://dmaus.name/ns/2023/schxslt", "handle-dynamic-errors")] = new XdmAtomicValue(false),
        });
        var stylesheet = new XdmDestination();
        transpiler.ApplyTemplates(schema, stylesheet);

        var executable = _processor.NewXsltCompiler().Compile(stylesheet.XdmNode);
        return new Compiled(this, executable, stylesheet.XdmNode);
    }

    private XdmNode LoadSchema(SchematronSource source)
    {
        XDocument document;
        using (var stream = OpenSchema(source.Uri))
        {
            document = XDocument.Load(stream, LoadOptions.PreserveWhitespace);
        }

        WrapSchemaLevelRules(document);
        DeclareXsPrefix(document);

        foreach (var (name, value) in source.Variables)
        {
            var variable = document.Root?.Elements(Sch + "let").SingleOrDefault(e => (string?)e.Attribute("name") == name)
                ?? throw new ArgumentException($"The Schematron schema has no schema-level variable '{name}'.", nameof(source));
            variable.SetAttributeValue("value", value);
        }

        var builder = _processor.NewDocumentBuilder();
        builder.BaseUri = source.Uri;
        return builder.Build(document);
    }

    /// <summary>
    /// ISO Schematron only allows rules inside patterns, but GİB's main schema also has rules directly under
    /// <c>sch:schema</c>. The ISO skeleton implementation, used by GİB's own tooling, runs them as one extra
    /// pattern; SchXslt2 would not find them. Moving them into a pattern of their own keeps GİB's behaviour
    /// without changing the files.
    /// </summary>
    private static void WrapSchemaLevelRules(XDocument document)
    {
        var rules = document.Root?.Elements(Sch + "rule").ToList() ?? [];
        if (rules.Count == 0)
        {
            return;
        }

        var pattern = new XElement(Sch + "pattern", new XAttribute("id", "schema-level-rules"));
        rules[0].AddBeforeSelf(pattern);
        foreach (var rule in rules)
        {
            rule.Remove();
            pattern.Add(rule);
        }
    }

    /// <summary>
    /// GİB's rules call <c>xs:date()</c> without declaring the <c>xs</c> prefix. The ISO skeleton declares it in every
    /// generated stylesheet, so the rules work there; declare it the same way unless the schema binds it itself.
    /// </summary>
    private static void DeclareXsPrefix(XDocument document)
    {
        var root = document.Root;
        if (root is null || root.Elements(Sch + "ns").Any(ns => (string?)ns.Attribute("prefix") == "xs"))
        {
            return;
        }

        root.AddFirst(new XElement(
            Sch + "ns",
            new XAttribute("prefix", "xs"),
            new XAttribute("uri", "http://www.w3.org/2001/XMLSchema")));
    }

    private static Stream OpenSchema(Uri uri) => EmbeddedResources.IsEmbedded(uri)
        ? EmbeddedResources.Open(uri)
        : File.OpenRead(uri.LocalPath);

    /// <summary>
    /// Serves embedded and local files, and refuses everything else, so that neither the rules nor a document can
    /// make the library reach the network. Local files are loaded here, not left to Saxon, because Saxon does not
    /// fall back to its own loading once a resolver is set: includes in a rule file would not be found.
    /// </summary>
    private IResource? Resolve(ResourceRequest request)
    {
        var uri = request.Uri;
        if (uri is null || !uri.IsAbsoluteUri)
        {
            return null;
        }

        if (EmbeddedResources.IsEmbedded(uri))
        {
            var builder = _processor.NewDocumentBuilder();
            builder.BaseUri = new Uri(uri.GetLeftPart(UriPartial.Path));
            using var stream = EmbeddedResources.Open(uri);
            return new NodeResource(builder.Build(stream));
        }

        if (uri.IsFile)
        {
            var builder = _processor.NewDocumentBuilder();
            builder.BaseUri = uri;
            using var stream = File.OpenRead(uri.LocalPath);
            using var reader = XmlReader.Create(stream, SecureXml.Settings(), uri.AbsoluteUri);
            return new NodeResource(builder.Build(reader));
        }

        throw new InvalidOperationException(
            $"Refusing to load '{uri}': the library never reaches the network. Download the file and load it from disk.");
    }

    private sealed class Compiled(SaxonSchematronEngine engine, XsltExecutable executable, XdmNode stylesheet) : ICompiledSchematron
    {
        private readonly Lazy<IReadOnlyList<SchematronAssertion>> _assertions = new(() => ReadAssertions(stylesheet));

        public IReadOnlyList<SchematronAssertion> Assertions => _assertions.Value;

        public IReadOnlyList<SchematronFailure> Validate(Stream document, CancellationToken cancellationToken)
        {
            var builder = engine._processor.NewDocumentBuilder();
            builder.BaseUri = new Uri("urn:ublvalidator:document");
            XdmNode input;
            using (var reader = XmlReader.Create(document, SecureXml.Settings()))
            {
                input = builder.Build(reader);
            }

            cancellationToken.ThrowIfCancellationRequested();

            var transformer = executable.Load30();
            transformer.XmlDocumentResolver = engine.Resolve;
            // Schema-level variables such as GİB's $senderId use absolute paths, which need the document as global context.
            transformer.GlobalContextItem = input;
            var output = new XdmDestination();
            transformer.ApplyTemplates(input, output);

            return ReadSvrl(XDocument.Parse(output.XdmNode.OuterXml));
        }

        /// <summary>
        /// Reads the assertions from the generated stylesheet rather than from the schema, so that they are exactly
        /// what runs: SchXslt2 writes each rule's context on <c>svrl:fired-rule</c> and each test on
        /// <c>svrl:failed-assert</c> or <c>svrl:successful-report</c> as literal attributes.
        /// </summary>
        private static List<SchematronAssertion> ReadAssertions(XdmNode stylesheet)
        {
            var assertions = new List<SchematronAssertion>();
            var context = string.Empty;
            foreach (var element in XDocument.Parse(stylesheet.OuterXml).Descendants())
            {
                if (element.Name == Svrl + "fired-rule")
                {
                    context = Unescape((string?)element.Attribute("context"));
                }
                else if ((element.Name == Svrl + "failed-assert" || element.Name == Svrl + "successful-report")
                    && element.Attribute("test") is { } test)
                {
                    assertions.Add(new SchematronAssertion(context, Unescape(test.Value)));
                }
            }

            return assertions;
        }

        // Literal attributes in the stylesheet are attribute value templates, so SchXslt2 doubles their braces.
        private static string Unescape(string? value) => (value ?? string.Empty).Replace("{{", "{", StringComparison.Ordinal).Replace("}}", "}", StringComparison.Ordinal);

        private static List<SchematronFailure> ReadSvrl(XDocument svrl)
        {
            var failures = new List<SchematronFailure>();
            var context = string.Empty;
            foreach (var element in svrl.Descendants())
            {
                if (element.Name == Svrl + "fired-rule")
                {
                    context = (string?)element.Attribute("context") ?? string.Empty;
                }
                else if (element.Name == Svrl + "failed-assert" || element.Name == Svrl + "successful-report")
                {
                    failures.Add(new SchematronFailure(
                        context,
                        (string?)element.Attribute("test") ?? string.Empty,
                        Normalize((string?)element.Element(Svrl + "text") ?? string.Empty),
                        (string?)element.Attribute("location"),
                        (string?)element.Attribute("id"),
                        (string?)element.Attribute("severity") ?? (string?)element.Attribute("role") ?? (string?)element.Attribute("flag")));
                }
            }

            return failures;
        }

        private static string Normalize(string message) => string.Join(' ', message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
