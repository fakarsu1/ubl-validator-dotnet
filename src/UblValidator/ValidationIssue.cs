namespace UblValidator;

/// <summary>Which validation step produced an issue.</summary>
public enum IssueSource
{
    /// <summary>XML Schema (XSD) validation.</summary>
    Schema,

    /// <summary>Schematron business rule validation.</summary>
    Schematron,
}

/// <summary>How serious an issue is. Only <see cref="Error"/> makes a document invalid.</summary>
public enum IssueSeverity
{
    /// <summary>The document breaks a rule.</summary>
    Error,

    /// <summary>The rule set flags the document but does not reject it.</summary>
    Warning,

    /// <summary>Informational message from the rule set.</summary>
    Info,
}

/// <summary>One problem found in a document.</summary>
public sealed record ValidationIssue
{
    /// <summary>Which step found the issue.</summary>
    public required IssueSource Source { get; init; }

    /// <summary>How serious the issue is.</summary>
    public required IssueSeverity Severity { get; init; }

    /// <summary>
    /// Code of the rule. For GİB rules this library assigns it (<c>TR-UBL-0042</c>): it always means the same rule
    /// and is never reused. For EN 16931 rules it is the publisher's own rule id (<c>BR-CO-15</c>).
    /// <see langword="null"/> when the rule has no code yet (a newer rule file, or your own rules): never guessed.
    /// Always <see langword="null"/> for schema issues.
    /// </summary>
    public string? Code { get; init; }

    /// <summary>Whether <see cref="Code"/> is set.</summary>
    public bool IsMapped => Code is not null;

    /// <summary>
    /// Hash of the rule's context and test, present on every Schematron issue even when <see cref="Code"/> is not.
    /// Identical for the same rule across rule set versions as long as the rule's condition is unchanged.
    /// </summary>
    public string? Fingerprint { get; init; }

    /// <summary>The message exactly as the rule set or the XML Schema validator wrote it.</summary>
    public required string Message { get; init; }

    /// <summary>XPath of the offending node (Schematron issues).</summary>
    public string? Location { get; init; }

    /// <summary>Line in the document (schema issues), when known.</summary>
    public int? LineNumber { get; init; }

    /// <summary>Column in the document (schema issues), when known.</summary>
    public int? LinePosition { get; init; }

    /// <summary>The <c>id</c> the Schematron source gave the assertion, passed through unchanged.</summary>
    public string? SourceRuleId { get; init; }

    /// <summary>The Schematron test expression that failed.</summary>
    public string? Test { get; init; }
}
