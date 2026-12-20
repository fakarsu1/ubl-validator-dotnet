using System.Text;
using System.Xml.Linq;
using Xunit;

namespace UblValidator.Tests;

public class En16931Tests
{
    private static readonly UblDocumentValidator Validator = new();

    private static readonly string Directory = Path.Combine(AppContext.BaseDirectory, "Samples", "En16931");

    private static string Example(string name) => File.ReadAllText(Path.Combine(Directory, "examples", name));

    private static ValidationReport Validate(string xml) =>
        Validator.Validate(Samples.FromString(xml), RuleSet.En16931, TestContext.Current.CancellationToken);

    [Theory]
    [InlineData("ubl-tc434-example1.xml")]
    [InlineData("ubl-tc434-creditnote1.xml")]
    public void Official_examples_pass(string name)
    {
        var report = Validate(Example(name));

        Assert.True(report.IsValid, string.Join("\n", report.Issues.Select(i => i.Message)));
        Assert.Empty(report.Issues);
        Assert.True(report.SchemaChecked);
        Assert.True(report.SchematronChecked);
        Assert.Equal("EN 16931", report.RuleSetName);
        Assert.Equal("1.3.17", report.RuleSetVersion);
    }

    [Fact]
    public void Broken_business_rule_is_reported_with_its_rule_id_as_code()
    {
        var xml = Example("ubl-tc434-example1.xml")
            .Replace("<cbc:CustomizationID>urn:cen.eu:en16931:2017</cbc:CustomizationID>", "", StringComparison.Ordinal);

        var report = Validate(xml);

        Assert.False(report.IsValid);
        var issue = Assert.Single(report.Issues);
        Assert.Equal(IssueSource.Schematron, issue.Source);
        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.Equal("BR-01", issue.Code);
        Assert.Equal("BR-01", issue.SourceRuleId);
        Assert.Matches("^[0-9a-f]{16}$", issue.Fingerprint);
    }

    [Fact]
    public void Warnings_do_not_make_a_document_invalid()
    {
        // UUID is valid UBL, but EN 16931 does not use it (rule UBL-CR-005, a warning).
        var xml = Example("ubl-tc434-example1.xml")
            .Replace("<cbc:ID>12115118</cbc:ID>", "<cbc:ID>12115118</cbc:ID><cbc:UUID>1b7f9c2e-0d3a-4c1e-9f55-2a6b8e4d7c10</cbc:UUID>", StringComparison.Ordinal);

        var report = Validate(xml);

        Assert.True(report.IsValid, string.Join("\n", report.Issues.Select(i => i.Message)));
        var issue = Assert.Single(report.Issues);
        Assert.Equal(IssueSeverity.Warning, issue.Severity);
        Assert.Equal("UBL-CR-005", issue.Code);
    }

    [Fact]
    public void Uses_the_OASIS_schemas()
    {
        var xml = Example("ubl-tc434-example1.xml")
            .Replace("<cbc:ID>12115118</cbc:ID>", "<cbc:Unexpected>x</cbc:Unexpected><cbc:ID>12115118</cbc:ID>", StringComparison.Ordinal);

        var report = Validate(xml);

        Assert.False(report.IsValid);
        Assert.False(report.SchematronChecked);
        var issue = Assert.Single(report.Issues);
        Assert.Equal(IssueSource.Schema, issue.Source);
        Assert.Contains("Unexpected", issue.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Other_document_types_are_rejected()
    {
        const string xml = """
            <ApplicationResponse xmlns="urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2" />
            """;

        var report = Validate(xml);

        Assert.False(report.IsValid);
        var issue = Assert.Single(report.Issues);
        Assert.Contains("does not cover this document type", issue.Message, StringComparison.Ordinal);
    }

    public static TheoryData<string> UnitTestFiles() =>
        [.. System.IO.Directory.GetFiles(Path.Combine(Directory, "unit"), "*.xml", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(Path.Combine(Directory, "unit"), f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)];

    /// <summary>
    /// Runs the publisher's own unit tests (test/*-unit-UBL in the EN 16931 repository). Each file holds documents
    /// and the rule ids expected to fail on them, limited to the rules in its scope. The documents are fragments
    /// written for the business rules alone, so the rules run without the XML Schema step.
    /// </summary>
    [Theory]
    [MemberData(nameof(UnitTestFiles))]
    public void Official_unit_tests_pass(string file)
    {
        XNamespace v = "http://difi.no/xsd/vefa/validator/1.0";
        var set = XDocument.Load(Path.Combine(Directory, "unit", file), LoadOptions.PreserveWhitespace);
        var scope = set.Root!.Element(v + "assert")!.Elements(v + "scope").Select(e => e.Value.Trim()).ToHashSet();

        var failures = new List<string>();
        var number = 0;
        foreach (var test in set.Root.Elements(v + "test"))
        {
            number++;
            var expected = test.Element(v + "assert")!;
            var document = test.Elements().Single(e => e.Name.Namespace != v);
            var bytes = Encoding.UTF8.GetBytes(new XDocument(document).ToString(SaveOptions.DisableFormatting));

            var found = RuleSet.En16931.Schematron
                .Validate(new MemoryStream(bytes), TestContext.Current.CancellationToken)
                .Where(f => f.Id is not null && scope.Contains(f.Id))
                .ToList();

            var errors = Ids(expected.Elements(v + "error"));
            var warnings = Ids(expected.Elements(v + "warning"));
            var foundErrors = found.Where(f => !IsWarning(f)).Select(f => f.Id!).ToHashSet();
            var foundWarnings = found.Where(IsWarning).Select(f => f.Id!).ToHashSet();
            if (!errors.SetEquals(foundErrors) || !warnings.SetEquals(foundWarnings))
            {
                failures.Add($"test {number}: expected errors [{string.Join(", ", errors)}] warnings [{string.Join(", ", warnings)}], "
                    + $"got errors [{string.Join(", ", foundErrors)}] warnings [{string.Join(", ", foundWarnings)}]");
            }
        }

        Assert.True(number > 0, "The file holds no tests.");
        Assert.True(failures.Count == 0, string.Join("\n", failures));

        static HashSet<string> Ids(IEnumerable<XElement> elements) => [.. elements.Select(e => e.Value.Trim())];

        static bool IsWarning(Schematron.SchematronFailure f) => string.Equals(f.Severity, "warning", StringComparison.OrdinalIgnoreCase);
    }
}
