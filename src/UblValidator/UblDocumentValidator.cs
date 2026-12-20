using System.Diagnostics;
using System.Xml;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using UblValidator.Schematron;

namespace UblValidator;

/// <summary>
/// Validates XML documents against a <see cref="RuleSet"/>: XML Schema first, then Schematron.
/// Thread-safe; create one and reuse it.
/// </summary>
/// <remarks>
/// A rule violation is reported in the <see cref="ValidationReport"/>, never thrown. Exceptions mean misuse
/// (a <see langword="null"/> argument), an I/O failure, or a broken rule set.
/// The document is never logged: it may hold tax numbers and other personal data.
/// </remarks>
public sealed partial class UblDocumentValidator
{
    private readonly ILogger _logger;

    /// <summary>Creates a validator.</summary>
    /// <param name="logger">Receives timings and issue counts at debug level. Optional.</param>
    public UblDocumentValidator(ILogger<UblDocumentValidator>? logger = null)
    {
        _logger = logger ?? NullLogger<UblDocumentValidator>.Instance;
    }

    /// <summary>Validates a document.</summary>
    /// <param name="document">The XML document. Read to the end; not closed.</param>
    /// <param name="ruleSet">The rules to apply, for example <see cref="RuleSet.GibEFatura"/>.</param>
    /// <param name="cancellationToken">Checked between validation steps.</param>
    public ValidationReport Validate(Stream document, RuleSet ruleSet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ruleSet);

        using var buffer = new MemoryStream();
        document.CopyTo(buffer);
        return Validate(buffer, ruleSet, cancellationToken);
    }

    /// <summary>
    /// Validates a document, reading it asynchronously. Use this where synchronous reads are not allowed, such as
    /// an ASP.NET Core request body. Validation itself is CPU-bound and runs on the calling thread.
    /// </summary>
    /// <inheritdoc cref="Validate(Stream, RuleSet, CancellationToken)"/>
    public async Task<ValidationReport> ValidateAsync(Stream document, RuleSet ruleSet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ruleSet);

        using var buffer = new MemoryStream();
        await document.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        return Validate(buffer, ruleSet, cancellationToken);
    }

    private ValidationReport Validate(MemoryStream document, RuleSet ruleSet, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();

        var issues = new List<ValidationIssue>();
        var schemaValidated = false;
        var wellFormed = true;
        try
        {
            var (root, line, position) = ReadRoot(Rewind(document));
            var schemas = ruleSet.Schemas;
            if (schemas is not null && schemas.Covers(root.Namespace))
            {
                issues.AddRange(schemas.Validate(Rewind(document), cancellationToken));
                schemaValidated = true;
            }
            else
            {
                CheckWellFormed(Rewind(document), cancellationToken);
                if (ruleSet.RootsWithoutSchema is { } known && !known.Contains(root))
                {
                    // No rule would match the document, so without this it would pass unchecked.
                    issues.Add(new ValidationIssue
                    {
                        Source = IssueSource.Schema,
                        Severity = IssueSeverity.Error,
                        Message = $"Rule set '{ruleSet.Name}' does not cover this document type: root element '{root.Name}' in "
                            + (root.Namespace.Length == 0 ? "no namespace." : $"namespace '{root.Namespace}'."),
                        LineNumber = line,
                        LinePosition = position,
                    });
                }
            }
        }
        catch (XmlException e)
        {
            wellFormed = false;
            issues.Add(new ValidationIssue
            {
                Source = IssueSource.Schema,
                Severity = IssueSeverity.Error,
                Message = e.Message,
                LineNumber = e.LineNumber,
                LinePosition = e.LinePosition,
            });
        }

        cancellationToken.ThrowIfCancellationRequested();

        var runSchematron = wellFormed && !issues.Any(i => i.Severity == IssueSeverity.Error);
        if (runSchematron)
        {
            foreach (var failure in ruleSet.Schematron.Validate(Rewind(document), cancellationToken))
            {
                issues.Add(ToIssue(failure, ruleSet.Codes));
            }
        }

        var report = new ValidationReport
        {
            Issues = issues,
            SchemaChecked = schemaValidated,
            SchematronChecked = runSchematron,
            RuleSetName = ruleSet.Name,
            RuleSetVersion = ruleSet.Version,
        };

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            var elapsed = Stopwatch.GetElapsedTime(started);
            LogValidated(ruleSet.Name, report.IsValid, issues.Count, elapsed.TotalMilliseconds);
        }
        return report;
    }

    private static ValidationIssue ToIssue(SchematronFailure failure, CodeMap codes)
    {
        var fingerprint = Fingerprint.Compute(failure.Context, failure.Test);
        return new ValidationIssue
        {
            Source = IssueSource.Schematron,
            Severity = failure.Severity?.ToUpperInvariant() switch
            {
                "WARNING" or "WARN" => IssueSeverity.Warning,
                "INFO" or "INFORMATION" => IssueSeverity.Info,
                _ => IssueSeverity.Error,
            },
            Code = codes.Find(fingerprint, failure.Id),
            Fingerprint = fingerprint,
            Message = failure.Message,
            Location = failure.Location,
            SourceRuleId = failure.Id,
            Test = failure.Test,
        };
    }

    private static MemoryStream Rewind(MemoryStream stream)
    {
        stream.Position = 0;
        return stream;
    }

    private static (XmlQualifiedName Name, int Line, int Position) ReadRoot(Stream document)
    {
        using var reader = XmlReader.Create(document, SecureXml.Settings());
        reader.MoveToContent();
        var position = (IXmlLineInfo)reader;
        return (new XmlQualifiedName(reader.LocalName, reader.NamespaceURI), position.LineNumber, position.LinePosition);
    }

    private static void CheckWellFormed(Stream document, CancellationToken cancellationToken)
    {
        using var reader = XmlReader.Create(document, SecureXml.Settings());
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Validated a document against {RuleSet}: valid={IsValid}, issues={IssueCount}, {ElapsedMs:F1} ms")]
    private partial void LogValidated(string ruleSet, bool isValid, int issueCount, double elapsedMs);
}
