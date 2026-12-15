using Xunit;

namespace UblValidator.Tests;

public class GibRuleSetTests
{
    private static readonly UblDocumentValidator Validator = new();

    private static ValidationReport Validate(string sample, RuleSet ruleSet)
    {
        using var stream = Samples.Open(sample);
        return Validator.Validate(stream, ruleSet, TestContext.Current.CancellationToken);
    }

    private static ValidationReport ValidateXml(string xml, RuleSet ruleSet)
    {
        using var stream = Samples.FromString(xml);
        return Validator.Validate(stream, ruleSet, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("TicariFaturaOrnegi.xml")]
    [InlineData("YTB_Satıs_Efatura.xml")]
    public void Valid_e_Fatura_samples_pass(string sample)
    {
        var report = Validate(sample, RuleSet.GibEFatura);

        Assert.True(report.IsValid, string.Join("\n", report.Issues.Select(i => i.Message)));
        Assert.True(report.SchemaChecked);
        Assert.True(report.SchematronChecked);
        Assert.Equal("GIB UBL-TR e-Fatura", report.RuleSetName);
    }

    [Fact]
    public void Valid_e_Arsiv_sample_passes()
    {
        var report = Validate("YTB_Satıs_EArşiv.xml", RuleSet.GibEArsiv);

        Assert.True(report.IsValid, string.Join("\n", report.Issues.Select(i => i.Message)));
    }

    [Fact]
    public void e_Arsiv_rules_reject_an_e_Fatura_profile()
    {
        var report = Validate("YTB_Satıs_Efatura.xml", RuleSet.GibEArsiv);

        var issue = Assert.Single(report.Issues);
        Assert.Contains("ProfileIDTypeEarchive", issue.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Broken_business_rule_is_reported_with_a_stable_code()
    {
        var xml = Samples.Read("TicariFaturaOrnegi.xml")
            .Replace("<cbc:ProfileID>TICARIFATURA</cbc:ProfileID>", "<cbc:ProfileID>UYDURMA</cbc:ProfileID>", StringComparison.Ordinal);

        var report = ValidateXml(xml, RuleSet.GibEFatura);

        Assert.False(report.IsValid);
        var issue = Assert.Single(report.Issues, i => i.Message.Contains("'UYDURMA'", StringComparison.Ordinal));
        Assert.Equal(IssueSource.Schematron, issue.Source);
        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.True(issue.IsMapped);
        Assert.Matches("^TR-UBL-[0-9]{4}$", issue.Code);
        Assert.Matches("^[0-9a-f]{16}$", issue.Fingerprint);
        Assert.EndsWith("Invoice[1]", issue.Location, StringComparison.Ordinal);
    }

    [Fact]
    public void Schema_error_stops_before_business_rules()
    {
        var xml = Samples.Read("TicariFaturaOrnegi.xml")
            .Replace("<cbc:ProfileID>", "<cbc:Unexpected>x</cbc:Unexpected><cbc:ProfileID>", StringComparison.Ordinal);

        var report = ValidateXml(xml, RuleSet.GibEFatura);

        Assert.False(report.IsValid);
        Assert.True(report.SchemaChecked);
        Assert.False(report.SchematronChecked);
        var issue = Assert.Single(report.Issues);
        Assert.Equal(IssueSource.Schema, issue.Source);
        Assert.Null(issue.Code);
        Assert.NotNull(issue.LineNumber);
    }

    [Fact]
    public void Envelope_is_checked_by_business_rules_only()
    {
        var report = Validate("1_TEMEL_FATURA_ZARF.xml", RuleSet.GibEFatura);

        Assert.False(report.SchemaChecked);
        Assert.True(report.SchematronChecked);
        // GİB's own 2021 sample predates the current rules (UBL 2.0, TR1.0).
        Assert.Contains(report.Issues, i => i.Message.Contains("UBLVersionID", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("<foo/>")]
    [InlineData("<Invoice/>")]
    [InlineData("<Invoice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-9\"/>")]
    [InlineData("<Order xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Order-2\"/>")]
    public void Unknown_document_type_is_an_error(string xml)
    {
        foreach (var ruleSet in new[] { RuleSet.GibEFatura, RuleSet.GibEArsiv, RuleSet.GibEIrsaliye })
        {
            var report = ValidateXml(xml, ruleSet);

            Assert.False(report.IsValid);
            Assert.False(report.SchemaChecked);
            Assert.False(report.SchematronChecked);
            var issue = Assert.Single(report.Issues);
            Assert.Contains("does not cover this document type", issue.Message, StringComparison.Ordinal);
            Assert.Equal(1, issue.LineNumber);
        }
    }

    [Theory]
    [InlineData("ProcessUserAccount")]
    [InlineData("CancelUserAccount")]
    public void User_account_documents_get_the_business_rules(string type)
    {
        var report = ValidateXml($"<{type} xmlns=\"http://www.hr-xml.org/3\"><ApplicationArea xmlns=\"http://www.openapplications.org/oagis/9\"/></{type}>", RuleSet.GibEFatura);

        Assert.True(report.SchematronChecked);
        Assert.Contains(report.Issues, i => i.Source == IssueSource.Schematron);
    }

    [Fact]
    public async Task Async_and_sync_give_the_same_result()
    {
        await using var stream = Samples.Open("TemelFaturaOrnegi.xml");
        var asyncReport = await Validator.ValidateAsync(stream, RuleSet.GibEFatura, TestContext.Current.CancellationToken);
        var syncReport = Validate("TemelFaturaOrnegi.xml", RuleSet.GibEFatura);

        Assert.Equal(syncReport.Issues, asyncReport.Issues);
        Assert.NotEmpty(syncReport.Issues);
    }

    [Fact]
    public void Validator_is_safe_to_share_between_threads()
    {
        var expected = Validate("TemelFaturaOrnegi.xml", RuleSet.GibEFatura).Issues;

        Parallel.For(0, 32, _ => Assert.Equal(expected, Validate("TemelFaturaOrnegi.xml", RuleSet.GibEFatura).Issues));
    }

    [Theory]
    [InlineData("Invoice")]
    [InlineData("CreditNote")]
    [InlineData("DespatchAdvice")]
    [InlineData("ReceiptAdvice")]
    [InlineData("ApplicationResponse")]
    public void Every_embedded_document_type_is_schema_validated(string type)
    {
        var report = ValidateXml($"<{type} xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:{type}-2\"/>", RuleSet.GibEFatura);

        Assert.True(report.SchemaChecked);
        Assert.False(report.SchematronChecked);
        Assert.All(report.Issues, i => Assert.Equal(IssueSource.Schema, i.Source));
        // An empty root is incomplete; an undeclared one would mean the schema was not loaded.
        Assert.DoesNotContain(report.Issues, i => i.Message.Contains("not declared", StringComparison.Ordinal));
        Assert.Contains(report.Issues, i => i.Message.Contains("incomplete", StringComparison.Ordinal));
    }

    [Fact]
    public void Cancellation_is_honoured()
    {
        using var stream = Samples.Open("TicariFaturaOrnegi.xml");

        Assert.ThrowsAny<OperationCanceledException>(() => Validator.Validate(stream, RuleSet.GibEFatura, new CancellationToken(canceled: true)));
    }
}
