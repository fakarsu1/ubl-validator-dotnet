using Xunit;

namespace UblValidator.Tests;

public sealed class CustomRuleSetTests : IDisposable
{
    private const string Schema = """
        <schema xmlns="http://purl.oclc.org/dsdl/schematron" queryBinding="xslt3">
          <ns prefix="cbc" uri="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"/>
          <let name="requiredNote" value="'PO'"/>
          <pattern>
            <rule context="*:Invoice">
              <assert id="order-note" test="starts-with(cbc:Note, $requiredNote)">The first note must start with <value-of select="$requiredNote"/>.</assert>
            </rule>
          </pattern>
        </schema>
        """;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sch");

    public CustomRuleSetTests() => File.WriteAllText(_path, Schema);

    public void Dispose() => File.Delete(_path);

    private static ValidationReport Validate(RuleSet ruleSet)
    {
        using var stream = Samples.Open("TicariFaturaOrnegi.xml");
        return new UblDocumentValidator().Validate(stream, ruleSet, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Own_rules_are_reported_without_a_code()
    {
        var report = Validate(RuleSet.FromSchematronFile(_path, "Company rules"));

        var issue = Assert.Single(report.Issues);
        Assert.Equal("Company rules", report.RuleSetName);
        Assert.False(report.SchemaChecked);
        Assert.Null(issue.Code);
        Assert.False(issue.IsMapped);
        Assert.NotNull(issue.Fingerprint);
        Assert.Equal("order-note", issue.SourceRuleId);
        Assert.Equal("The first note must start with PO.", issue.Message);
    }

    [Fact]
    public void Schema_variables_can_be_replaced()
    {
        var report = Validate(RuleSet.FromSchematronFile(_path, variables: new Dictionary<string, string> { ["requiredNote"] = "''" }));

        Assert.Empty(report.Issues);
    }

    [Fact]
    public void Unknown_variable_is_refused()
    {
        var ruleSet = RuleSet.FromSchematronFile(_path, variables: new Dictionary<string, string> { ["typo"] = "'x'" });

        Assert.Throws<ArgumentException>(ruleSet.Warmup);
    }

    [Fact]
    public void Includes_are_resolved_relative_to_the_file()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(directory.FullName, "parts"));
            File.WriteAllText(Path.Combine(directory.FullName, "parts", "invoice.sch"), """
                <pattern xmlns="http://purl.oclc.org/dsdl/schematron">
                  <rule context="*:Invoice">
                    <assert id="from-include" test="false()">Comes from the included file.</assert>
                  </rule>
                </pattern>
                """);
            var main = Path.Combine(directory.FullName, "main.sch");
            File.WriteAllText(main, """
                <schema xmlns="http://purl.oclc.org/dsdl/schematron" queryBinding="xslt3">
                  <include href="parts/invoice.sch"/>
                </schema>
                """);

            var report = Validate(RuleSet.FromSchematronFile(main));

            Assert.Equal("from-include", Assert.Single(report.Issues).SourceRuleId);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Rules_cannot_reach_the_network()
    {
        File.WriteAllText(_path, Schema.Replace(
            "starts-with(cbc:Note, $requiredNote)",
            "count(doc('http://localhost:9/never')/*) = 1",
            StringComparison.Ordinal));

        var error = Assert.ThrowsAny<Exception>(() => Validate(RuleSet.FromSchematronFile(_path)));
        Assert.Contains("never reaches the network", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Warnings_and_information_do_not_make_a_document_invalid()
    {
        File.WriteAllText(_path, """
            <schema xmlns="http://purl.oclc.org/dsdl/schematron" queryBinding="xslt3">
              <pattern>
                <rule context="*:Invoice">
                  <assert test="false()" role="warning">A warning.</assert>
                  <report test="true()" role="info">A note.</report>
                </rule>
              </pattern>
            </schema>
            """);

        var report = Validate(RuleSet.FromSchematronFile(_path));

        Assert.True(report.IsValid);
        Assert.Equal([IssueSeverity.Warning, IssueSeverity.Info], report.Issues.Select(i => i.Severity));
    }
}
