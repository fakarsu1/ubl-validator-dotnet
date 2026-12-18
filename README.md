# UblValidator.Net

UBL XSD + Schematron validation for .NET. Built-in **GİB UBL-TR** rules for Turkish **e-Fatura**, **e-Arşiv** and **e-İrsaliye**.

- Runs the **official GİB Schematron rules** unchanged: all 494 checks, not a hand-written subset.
- Validates against GİB's **UBL-TR XML Schemas** first, then runs the business rules.
- Gives every GİB rule a **stable issue code** (`TR-UBL-0042`) that your code can rely on across rule updates.
- Works **offline**: rule files are embedded in the package, and the library never reaches the network.
- Runs **your own Schematron rules** as well.

```
dotnet add package UblValidator.Net
```

Requires .NET 10 or later.

## Usage

```csharp
using UblValidator;

var validator = new UblDocumentValidator();   // thread-safe: create once, reuse

using var stream = File.OpenRead("invoice.xml");
var report = validator.Validate(stream, RuleSet.GibEArsiv);

if (!report.IsValid)
{
    foreach (var issue in report.Issues)
    {
        Console.WriteLine($"{issue.Code} {issue.Message} at {issue.Location ?? $"line {issue.LineNumber}"}");
    }
}
```

`IsValid` and `Issues` are all most applications need. Each issue says whether it came from the XML Schema or the business rules (`Source`), and carries a stable `Code` for GİB rules.

### ASP.NET Core and dependency injection

```csharp
builder.Services.AddUblValidator(o => o.WarmupOnStartup(RuleSet.GibEFatura, RuleSet.GibEArsiv));
```

- `AddUblValidator()` registers `UblDocumentValidator` as a singleton. It uses the application's logging: timings at debug level, never the document, which may contain tax numbers and other personal data.
- `WarmupOnStartup` compiles the rules while the application starts and logs each rule set with its version (`Rule set 'GIB UBL-TR e-Fatura' 2026.07.27 ready in 1.9 s`). Without it, the first validation waits about two seconds for the compilation.

Then inject the validator. Use `ValidateAsync` where synchronous reads are not allowed, such as a request body:

```csharp
app.MapPost("/validate", async (HttpRequest request, UblDocumentValidator validator, CancellationToken ct) =>
{
    var report = await validator.ValidateAsync(request.Body, RuleSet.GibEFatura, ct);
    return report.IsValid ? Results.Ok() : Results.UnprocessableEntity(report.Issues);
});
```

### Rule sets

| Rule set | Use for |
|---|---|
| `RuleSet.GibEFatura` | e-Fatura: invoices, application responses and their envelopes |
| `RuleSet.GibEArsiv` | e-Arşiv invoices: the e-Fatura rules, with `ProfileID` restricted to `EARSIVFATURA` |
| `RuleSet.GibEIrsaliye` | e-İrsaliye: despatch advices, receipt advices and their envelopes |
| `RuleSet.FromSchematronFile(path)` | your own ISO Schematron rules |

GİB publishes the e-Fatura and e-İrsaliye rules as one set, which picks the rules by document type. `GibEIrsaliye` therefore runs the same rules as `GibEFatura` under its own name, and the two are compiled only once.

A rule set is compiled on first use, which takes about two seconds. To do it at startup instead, use `WarmupOnStartup` (see above) or call `RuleSet.GibEFatura.Warmup()`. Naming the same rule set twice does no harm: it is compiled once.

### The report

- `IsValid` is `false` when there is at least one issue with severity `Error`.
- XML Schema validation runs first. If it finds errors, the Schematron rules do not run, because business rules on a malformed document give misleading results. `SchemaChecked` and `SchematronChecked` tell you which steps ran, not whether they passed.
- GİB envelopes (`StandardBusinessDocument`) and user account documents have no UBL schema, so they get the Schematron rules only.
- With the GİB rule sets, a document of any other type is an error, so a wrong root element or namespace never passes unchecked. Your own Schematron rules accept any document.
- Malformed XML is reported as an issue, not thrown. DTDs and external entities are refused.

Each `ValidationIssue` has these properties:

| Property | |
|---|---|
| `Code` | Stable code such as `TR-UBL-0042`, or `null`. See below. |
| `Fingerprint` | Hash of the rule's context and test. Present on every Schematron issue. |
| `Message` | The message exactly as the rules wrote it. GİB's messages are in Turkish. |
| `Location` | XPath of the offending node (Schematron issues). |
| `LineNumber`, `LinePosition` | Position in the document (schema issues). |
| `Source`, `Severity`, `Test`, `SourceRuleId` | Which step found the issue, how serious it is, the failing test expression, and the rule's own `id` if the Schematron source gave one. |

### Issue codes: the guarantee

GİB's rules have no identifiers, only Turkish messages, so this library assigns the codes. They follow three rules:

1. **A code always means the same rule.** It is tied to the rule's context and test expression. It is never reused, renumbered or moved to another rule.
2. **A changed rule gets a new code.** If GİB only rewords a message, the code stays the same. If GİB changes what a rule checks, the rule gets a new code and the old one is retired. A maintainer may keep the old code only after reviewing that the meaning is unchanged, and must give the reason in the pull request.
3. **Nothing is guessed.** A rule with no code yet gets `Code = null`, never a nearby code. This happens with rules newer than this package and with your own rule files. Use `Fingerprint` to recognise such rules.

The full list, with each rule's context and test, is in [`codes.json`](https://github.com/fakarsu1/ubl-validator-dotnet/blob/main/src/UblValidator/RuleSets/Gib/codes.json). Release notes list every added and retired code.

### Your own rules

Company-specific checks, such as a required order reference in a note, can be written as ISO Schematron and run with the same validator:

```xml
<schema xmlns="http://purl.oclc.org/dsdl/schematron" queryBinding="xslt3">
  <ns prefix="cbc" uri="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"/>
  <let name="prefix" value="'PO-'"/>
  <pattern>
    <rule context="/*:Invoice">
      <assert id="order-reference" test="cbc:Note[starts-with(., $prefix)]">
        A note must hold the order reference, starting with <value-of select="$prefix"/>.
      </assert>
    </rule>
  </pattern>
</schema>
```

Register the file under a name. It is loaded once, compiled at startup, and injected by that name:

```csharp
builder.Services.AddUblValidator(o => o
    .WarmupOnStartup(RuleSet.GibEFatura)
    .AddSchematronFile("company", "rules/company.sch"));
```

To run your rules **on top of GİB's**, validate twice and combine the issues:

```csharp
public sealed class InvoiceChecker(
    UblDocumentValidator validator,
    [FromKeyedServices("company")] RuleSet companyRules)
{
    public async Task<IReadOnlyList<ValidationIssue>> CheckAsync(byte[] xml, CancellationToken ct)
    {
        using var gib = new MemoryStream(xml);
        var gibReport = await validator.ValidateAsync(gib, RuleSet.GibEFatura, ct);

        using var own = new MemoryStream(xml);
        var companyReport = await validator.ValidateAsync(own, companyRules, ct);

        return [.. gibReport.Issues, .. companyReport.Issues];
    }
}
```

To run **only** your rules, validate once with `companyRules`.

- Without dependency injection, create the rule set once and reuse it: `RuleSet.FromSchematronFile("rules/company.sch")`. Each call compiles the rules again.
- Values of `let` variables can be replaced without editing the file. Each value is an XPath expression, so quote strings: `AddSchematronFile("company", path, new Dictionary<string, string> { ["prefix"] = "'SO-'" })`. An unknown name is an error.
- Includes are resolved relative to the file. The rules may read local files but never the network: to use rules from a URL, download them yourself, ideally checking a hash, and load the local file.
- Issues carry `SourceRuleId` (the assertion's `id`) and `Fingerprint`, but no `Code`.

## Where the rules come from

Every GİB file is a byte-identical copy of GİB's official downloads, recorded with its SHA-256 in [`manifest.json`](https://github.com/fakarsu1/ubl-validator-dotnet/blob/main/src/UblValidator/RuleSets/Gib/manifest.json):

- [e-Fatura package](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/e-FaturaPaketi.zip): the Schematron rules.
- [UBL-TR 1.2.1 package](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/UBL-TR1.2.1_Paketi.zip): the UBL-TR schemas, GİB's stricter version of the UBL 2.1 schemas (for example, `UBLExtensions` and `ProfileID` are required).

CI checks the copies against GİB's site every week and opens an issue when GİB publishes new files.

Two features of GİB's files are handled in memory, without changing the files. Both match the ISO Schematron reference implementation that GİB's files were written for:

- Rules placed directly under `sch:schema` run as one extra pattern.
- The `xs` prefix is declared for `xs:date()`.

One difference from validators built with the ISO skeleton (the compiler behind many older GİB validators):
the skeleton never visits attributes, because of a bug in how it detects them. Three GİB rules check attributes
against code lists: `currencyID`, `unitCode` and `mimeCode`. Those validators skip the three rules. This library
runs them, as GİB wrote them. With the current GİB rules, this is the only difference in results.

## Disclaimer

This library checks documents against the rules GİB publishes. **It does not guarantee that GİB, an integrator or a recipient will accept a document.** Responsibility for the documents you issue stays with you. The software is provided "as is", without warranty of any kind; see [LICENSE](https://github.com/fakarsu1/ubl-validator-dotnet/blob/main/LICENSE).

## Contributing

Bug reports, rule updates and rule sets for other countries are welcome. See [CONTRIBUTING.md](https://github.com/fakarsu1/ubl-validator-dotnet/blob/main/CONTRIBUTING.md). Report security problems privately; see [SECURITY.md](https://github.com/fakarsu1/ubl-validator-dotnet/blob/main/SECURITY.md).

## License

[MIT](https://github.com/fakarsu1/ubl-validator-dotnet/blob/main/LICENSE). Bundled third-party files keep their own terms; see [THIRD-PARTY-NOTICES.md](https://github.com/fakarsu1/ubl-validator-dotnet/blob/main/THIRD-PARTY-NOTICES.md).
