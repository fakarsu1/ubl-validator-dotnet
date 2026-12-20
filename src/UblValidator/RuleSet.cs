using System.Xml;
using UblValidator.Schematron;
using UblValidator.Xsd;

namespace UblValidator;

/// <summary>
/// A set of rules to validate against: a Schematron schema, optionally with XML Schemas and stable issue codes.
/// Instances are immutable and thread-safe; the Schematron schema is compiled once, on first use, and reused.
/// </summary>
public sealed class RuleSet
{
    private static readonly Lazy<RuleSet> GibEFaturaInstance = new(() => Gib.Create("GIB UBL-TR e-Fatura", "efatura"));
    private static readonly Lazy<RuleSet> GibEArsivInstance = new(() => Gib.Create("GIB UBL-TR e-Arşiv", "earchive"));

    // GİB publishes one set of rules for both, so they are compiled once and shared; only the name differs.
    private static readonly Lazy<RuleSet> GibEIrsaliyeInstance = new(() => new RuleSet("GIB UBL-TR e-İrsaliye", GibEFatura));

    private static readonly Lazy<RuleSet> En16931Instance = new(En16931Rules.Create);

    private readonly Lazy<ICompiledSchematron> _schematron;
    private readonly Lazy<SchemaSet?> _schemas;

    internal RuleSet(
        string name,
        string? version,
        SchematronSource schematron,
        Func<SchemaSet?> schemas,
        CodeMap codes,
        IReadOnlySet<XmlQualifiedName>? rootsWithoutSchema = null)
    {
        Name = name;
        Version = version;
        Codes = codes;
        RootsWithoutSchema = rootsWithoutSchema;
        _schematron = new Lazy<ICompiledSchematron>(() => SaxonSchematronEngine.Instance.Compile(schematron));
        _schemas = new Lazy<SchemaSet?>(schemas);
    }

    private RuleSet(string name, RuleSet rules)
    {
        Name = name;
        Version = rules.Version;
        Codes = rules.Codes;
        RootsWithoutSchema = rules.RootsWithoutSchema;
        _schematron = rules._schematron;
        _schemas = rules._schemas;
    }

    /// <summary>
    /// GİB rules for <b>e-Fatura</b>: invoices (<c>Invoice</c>), application responses
    /// (<c>ApplicationResponse</c>) and their envelopes. For e-Arşiv invoices use <see cref="GibEArsiv"/>.
    /// </summary>
    public static RuleSet GibEFatura => GibEFaturaInstance.Value;

    /// <summary>
    /// GİB rules for <b>e-Arşiv</b> invoices (<c>Invoice</c>): the e-Fatura rules, with <c>ProfileID</c> restricted
    /// to <c>EARSIVFATURA</c>.
    /// </summary>
    public static RuleSet GibEArsiv => GibEArsivInstance.Value;

    /// <summary>
    /// GİB rules for <b>e-İrsaliye</b>: despatch advices (<c>DespatchAdvice</c>), receipt advices
    /// (<c>ReceiptAdvice</c>, the reply to a despatch advice) and their envelopes.
    /// </summary>
    /// <remarks>
    /// GİB publishes e-Fatura and e-İrsaliye rules as one set, which picks the rules by document type. This rule set
    /// therefore applies the same rules as <see cref="GibEFatura"/> under its own name in reports. The two share one
    /// compilation, so warming up both costs no more than warming up one.
    /// </remarks>
    public static RuleSet GibEIrsaliye => GibEIrsaliyeInstance.Value;

    /// <summary>
    /// The European standard <b>EN 16931</b> in UBL syntax: invoices (<c>Invoice</c>) and credit notes
    /// (<c>CreditNote</c>), checked against the OASIS UBL 2.1 schemas and the CEN/TC 434 business rules.
    /// </summary>
    /// <remarks>
    /// <see cref="ValidationIssue.Code"/> is the rule's own id, such as <c>BR-CO-15</c>. Many rules are warnings,
    /// for example <c>UBL-CR-*</c> for elements EN 16931 does not use; warnings do not make a document invalid.
    /// This is the core standard; national and Peppol rules (XRechnung, Peppol BIS) add their own on top.
    /// </remarks>
    public static RuleSet En16931 => En16931Instance.Value;

    /// <summary>Name of the rule set, shown in reports.</summary>
    public string Name { get; }

    /// <summary>Version of the rule files, when known.</summary>
    public string? Version { get; }

    internal CodeMap Codes { get; }

    /// <summary>
    /// Root elements the rules cover although there is no XML Schema for them. A document that is neither here nor
    /// covered by <see cref="Schemas"/> is an error; <see langword="null"/> accepts any document.
    /// </summary>
    internal IReadOnlySet<XmlQualifiedName>? RootsWithoutSchema { get; }

    internal ICompiledSchematron Schematron => _schematron.Value;

    internal SchemaSet? Schemas => _schemas.Value;

    /// <summary>
    /// Loads your own ISO Schematron schema from a file. Includes are resolved relative to the file.
    /// Issues from it carry no <see cref="ValidationIssue.Code"/>; use <see cref="ValidationIssue.Fingerprint"/>
    /// or <see cref="ValidationIssue.SourceRuleId"/> to recognise them.
    /// </summary>
    /// <remarks>
    /// Create the rule set once and reuse it: the rules are compiled on first use and kept in this instance, so
    /// every call to this method compiles them again. With dependency injection, use
    /// <c>UblValidatorOptions.AddSchematronFile</c>, which does this for you.
    /// </remarks>
    /// <param name="path">Path of the Schematron schema.</param>
    /// <param name="name">Name shown in reports; defaults to the file name.</param>
    /// <param name="variables">
    /// Values for schema-level <c>let</c> variables, replacing the values written in the file. Each value is an
    /// XPath expression, so quote strings: <c>"'earchive'"</c>.
    /// </param>
    public static RuleSet FromSchematronFile(
        string path,
        string? name = null,
        IReadOnlyDictionary<string, string>? variables = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Schematron schema not found.", fullPath);
        }

        return new RuleSet(
            name ?? Path.GetFileName(fullPath),
            version: null,
            new SchematronSource(new Uri(fullPath), variables ?? new Dictionary<string, string>()),
            schemas: () => null,
            CodeMap.Empty);
    }

    /// <summary>
    /// Compiles the Schematron schema now instead of on first validation, for example at startup. Compiling the
    /// GİB rules takes about two seconds. With dependency injection, use <c>UblValidatorOptions.WarmupOnStartup</c>.
    /// </summary>
    public void Warmup() => _ = Schematron;
}
