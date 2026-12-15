namespace UblValidator;

/// <summary>The result of validating one document.</summary>
public sealed record ValidationReport
{
    /// <summary>
    /// The overall result: <see langword="true"/> when no issue has <see cref="IssueSeverity.Error"/> severity.
    /// Warnings and information do not make a document invalid. This is usually the only flag you need.
    /// </summary>
    public bool IsValid => !Issues.Any(i => i.Severity == IssueSeverity.Error);

    /// <summary>
    /// Everything found, schema issues first. <see cref="ValidationIssue.Source"/> tells whether an issue came from
    /// the XML Schema or from the business rules.
    /// </summary>
    public required IReadOnlyList<ValidationIssue> Issues { get; init; }

    /// <summary>
    /// Whether XML Schema validation <em>ran</em>, not whether it passed; see <see cref="IsValid"/> for that.
    /// <see langword="false"/> when the rule set has no schema for the document's root element (for example a GİB
    /// envelope) or has no schemas at all.
    /// </summary>
    public required bool SchemaChecked { get; init; }

    /// <summary>
    /// Whether the Schematron business rules <em>ran</em>, not whether they passed; see <see cref="IsValid"/> for
    /// that. <see langword="false"/> when the document is not well-formed, fails XML Schema validation or is of a type
    /// the rule set does not cover, because business rules on such a document give misleading results.
    /// </summary>
    public required bool SchematronChecked { get; init; }

    /// <summary>Name of the rule set used.</summary>
    public required string RuleSetName { get; init; }

    /// <summary>Version of the rule set used, when known.</summary>
    public string? RuleSetVersion { get; init; }
}
