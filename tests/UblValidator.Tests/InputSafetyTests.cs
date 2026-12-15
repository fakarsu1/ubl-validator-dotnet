using Xunit;

namespace UblValidator.Tests;

public class InputSafetyTests
{
    private static readonly UblDocumentValidator Validator = new();

    private static ValidationReport ValidateXml(string xml)
    {
        using var stream = Samples.FromString(xml);
        return Validator.Validate(stream, RuleSet.GibEFatura, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Malformed_xml_is_an_issue_not_an_exception()
    {
        var report = ValidateXml("<Invoice><unclosed></Invoice>");

        Assert.False(report.IsValid);
        Assert.False(report.SchematronChecked);
        var issue = Assert.Single(report.Issues);
        Assert.Equal(IssueSource.Schema, issue.Source);
        Assert.NotNull(issue.LineNumber);
    }

    [Fact]
    public void External_entities_are_never_resolved()
    {
        var secret = Path.GetTempFileName();
        File.WriteAllText(secret, "SECRET");
        try
        {
            var report = ValidateXml($"""
                <?xml version="1.0"?>
                <!DOCTYPE Invoice [ <!ENTITY x SYSTEM "file://{secret}"> ]>
                <Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2">&x;</Invoice>
                """);

            Assert.False(report.IsValid);
            Assert.DoesNotContain(report.Issues, i => i.Message.Contains("SECRET", StringComparison.Ordinal));
        }
        finally
        {
            File.Delete(secret);
        }
    }
}
