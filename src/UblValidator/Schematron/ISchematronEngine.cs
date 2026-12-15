namespace UblValidator.Schematron;

/// <summary>
/// Compiles and runs Schematron schemas. The only place that knows which XSLT processor is used, so that the
/// processor can be replaced without touching the public API.
/// </summary>
internal interface ISchematronEngine
{
    ICompiledSchematron Compile(SchematronSource source);
}

/// <summary>A compiled schema, safe to use from many threads at once.</summary>
internal interface ICompiledSchematron
{
    /// <summary>Every assertion and report in the schema after includes and abstract rules are expanded.</summary>
    IReadOnlyList<SchematronAssertion> Assertions { get; }

    IReadOnlyList<SchematronFailure> Validate(Stream document, CancellationToken cancellationToken);
}

/// <summary>An assertion with the context of the rule it runs in: what a <see cref="Fingerprint"/> is computed from.</summary>
internal sealed record SchematronAssertion(string Context, string Test);

/// <summary>A Schematron schema and values that replace its schema-level <c>let</c> variables (XPath expressions).</summary>
internal sealed record SchematronSource(Uri Uri, IReadOnlyDictionary<string, string> Variables);

/// <summary>A failed assertion or successful report, as written in the SVRL output.</summary>
internal sealed record SchematronFailure(
    string Context,
    string Test,
    string Message,
    string? Location,
    string? Id,
    string? Severity);
