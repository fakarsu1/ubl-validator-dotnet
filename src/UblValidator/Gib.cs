using UblValidator.Schematron;
using UblValidator.Xsd;

namespace UblValidator;

/// <summary>The GİB UBL-TR rule files embedded in this assembly. See RuleSets/Gib/manifest.json for their origin.</summary>
internal static class Gib
{
    private const string Root = "RuleSets/Gib/";

    public static RuleSet Create(string name, string type)
    {
        var manifest = Manifest.Load(Root + "manifest.json");
        return new RuleSet(
            name,
            manifest.Version,
            new SchematronSource(
                EmbeddedResources.UriOf(Root + "schematron/UBL-TR_Main_Schematron.xml"),
                // GİB parameterises its rules with this schema variable; see "Açıklamalar.txt" in the e-Fatura package.
                new Dictionary<string, string> { ["type"] = $"'{type}'" }),
            () => SchemaSet.LoadEmbedded(
                [Root + "xsd/ubl/common/UBL-xmldsig-core-schema-2.1.xsd"],
                Root + "xsd/ubl/maindoc/UBL-Invoice-2.1.xsd",
                Root + "xsd/ubl/maindoc/UBL-ApplicationResponse-2.1.xsd",
                Root + "xsd/ubl/maindoc/UBL-DespatchAdvice-2.1.xsd",
                Root + "xsd/ubl/maindoc/UBL-ReceiptAdvice-2.1.xsd",
                Root + "xsd/ubl/maindoc/UBL-CreditNote-2.1.xsd"),
            CodeMap.LoadEmbedded(Root + "codes.json"));
    }
}
