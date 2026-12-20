# Third-party notices

UblValidator.Net is MIT-licensed. It embeds or depends on the following, which keep their own terms.

## Embedded files

| Files | Origin | Terms |
|---|---|---|
| `RuleSets/Gib/schematron/*` | Gelir İdaresi Başkanlığı (GİB), [e-Fatura package](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/e-FaturaPaketi.zip) | Published by GİB for use by e-Fatura and e-Arşiv implementers. Copied unchanged. |
| `RuleSets/Gib/xsd/ubl/*` | GİB's version of the OASIS Universal Business Language 2.1 schemas, from the [UBL-TR 1.2.1 package](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/UBL-TR1.2.1_Paketi.zip). Includes schemas derived from W3C XML Signature and ETSI XAdES. | OASIS IPR Policy; the copyright notices in the files apply. Copied unchanged. |
| `RuleSets/En16931/schematron/*` | [EN 16931 validation artefacts](https://github.com/ConnectingEurope/eInvoicing-EN16931) 1.3.17, the official Schematron files of CEN/TC 434 | European Union Public Licence 1.2; see `licenses/EN16931/LICENSE.txt`. Copied unchanged; the source is at the link. |
| `RuleSets/En16931/xsd/*` | [OASIS Universal Business Language 2.1](https://docs.oasis-open.org/ubl/os-UBL-2.1/), runtime schemas. Includes schemas derived from W3C XML Signature and ETSI XAdES. | OASIS IPR Policy; the copyright notices in the files apply. Copied unchanged. |
| `Schematron/SchXslt2/transpile.xsl` | [SchXslt2](https://codeberg.org/SchXslt/schxslt2) 1.11.4, © David Maus | MIT; see `Schematron/SchXslt2/LICENSE`. |

GİB has not stated terms for redistributing its files. They are included unchanged, with their source, so
that the library works offline. If you represent GİB and want them removed, please open an issue.

## Package dependencies

| Package | Terms |
|---|---|
| [SaxonCS-HE](https://www.nuget.org/packages/SaxonCS-HE), © Saxonica Ltd | Mozilla Public License 2.0 |
| [Microsoft.Extensions.Hosting.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Hosting.Abstractions) | MIT |
| [Microsoft.Extensions.Logging.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Abstractions) | MIT |
