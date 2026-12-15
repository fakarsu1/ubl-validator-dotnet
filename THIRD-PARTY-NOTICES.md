# Third-party notices

UblValidator.Net is MIT-licensed. It embeds or depends on the following, which keep their own terms.

## Embedded files

| Files | Origin | Terms |
|---|---|---|
| `RuleSets/Gib/schematron/*` | Gelir İdaresi Başkanlığı (GİB), [e-Fatura package](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/e-FaturaPaketi.zip) | Published by GİB for use by e-Fatura and e-Arşiv implementers. Copied unchanged. |
| `RuleSets/Gib/xsd/ubl/*` | OASIS Universal Business Language 2.1, as distributed in GİB's [UBL-TR 1.2.1 package](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/UBL-TR1.2.1_Paketi.zip). Includes schemas derived from W3C XML Signature and ETSI XAdES. | OASIS IPR Policy; the copyright notice in each file applies. Copied unchanged. |
| `Schematron/SchXslt2/transpile.xsl` | [SchXslt2](https://codeberg.org/SchXslt/schxslt2) 1.11.4, © David Maus | MIT; see `Schematron/SchXslt2/LICENSE`. |

GİB has not stated terms for redistributing its files. They are included unchanged, with their source, so
that the library works offline. If you represent GİB and want them removed, please open an issue.

## Package dependencies

| Package | Terms |
|---|---|
| [SaxonCS-HE](https://www.nuget.org/packages/SaxonCS-HE), © Saxonica Ltd | Mozilla Public License 2.0 |
| [Microsoft.Extensions.Hosting.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Hosting.Abstractions) | MIT |
| [Microsoft.Extensions.Logging.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Abstractions) | MIT |
