# Contributing

Thanks for helping. Bug reports, rule updates, rule sets for other countries, and code are all welcome.

## Ground rules

- **Discuss big changes first.** Open an issue before a new feature or an API change.
- **Every change comes with a test.** A feature is not done without a test and, if users see it, a README example.
- **Write commit messages in plain English.** Say what changed and why. No special format is required.
- **Sign off your commits** ([DCO](https://developercertificate.org/)): `git commit -s` adds a `Signed-off-by` line. It
  certifies that you wrote the change or have the right to submit it under the project's license.

## Coding principles

- **Keep it simple.** Build what is needed now, not what might be needed later.
- **Keep the public API small.** Make types `internal` and `sealed` unless there is a reason not to. Package
  validation guards against breaking changes.
- **Report rule violations; don't throw them.** Exceptions are for misuse, I/O failures and broken rule sets.
- **Never go online at run time.** Rule files are embedded. Documents are parsed without DTDs or external entities.
- **Never log a document.** It may hold personal data.
- **Dependencies:** SaxonCS-HE, `System.Text.Json`, `Microsoft.Extensions.Logging.Abstractions` and
  `Microsoft.Extensions.Hosting.Abstractions` only. Adding one needs a discussion.
- **Tests:** xUnit, with real documents. Test behaviour; don't mock the library's own code.
- **Measure before optimizing.**

The build treats warnings as errors and enforces `.editorconfig`.

```
dotnet build
dotnet test --project tests/UblValidator.Tests
```

## Updating the GİB rules

CI checks the embedded files against GİB's site every week, and opens an issue when GİB publishes new files.

1. Download the new packages from the URLs in `src/UblValidator/RuleSets/Gib/manifest.json`. Copy the changed
   files over the old ones **without editing them**.
2. Update `version`, `retrieved` and every changed file's `sha256` in `manifest.json`.
3. Run `dotnet run --project tools/CodeRegistry`. New rules get new codes, and removed rules are marked `retired`.
4. Run `dotnet run scripts/verify-gib-rules.cs` and the tests.
5. In the pull request, write `Closes #<issue number>` and list the added and retired codes. If a rule only changed
   its expression and you believe its meaning is the same, you may keep its old code: edit `codes.json` by hand and
   explain why. A maintainer must approve this, and the append-only check must be overridden.

## Issue codes are append-only

Applications act on codes, so a code must keep its meaning forever. CI rejects a pull request that removes a code
or points it at a different rule. Retiring a code is allowed; reusing one is not.

## Rule sets for other countries

Rule sets for other countries are welcome, for example Peppol BIS, XRechnung or ZATCA. Open a "New rule set"
issue first. Each rule set needs:

- **Official files, unchanged.** Every file comes from an official source and is listed in a `manifest.json`
  with its URL and SHA-256, so that CI can check it. If the publisher's terms do not allow redistribution, we
  will find another way together. Corrections to official rules go in a separate, clearly marked file.
- **Tests** with the publisher's sample documents, both valid ones and ones broken on purpose.
- **A reviewer.** The contributor is listed in the manifest as the reviewer for that rule set. Reviewers are asked
  to review changes to it. Merging stays with the maintainer.
