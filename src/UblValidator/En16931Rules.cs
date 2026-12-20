using System.Xml;
using UblValidator.Schematron;
using UblValidator.Xsd;

namespace UblValidator;

/// <summary>
/// The EN 16931 rule files embedded in this assembly: the CEN/TC 434 Schematron for UBL and the OASIS UBL 2.1
/// schemas. See RuleSets/En16931/manifest.json for their origin.
/// </summary>
internal static class En16931Rules
{
    private const string Root = "RuleSets/En16931/";

    public static RuleSet Create()
    {
        var manifest = Manifest.Load(Root + "manifest.json");
        return new RuleSet(
            "EN 16931",
            manifest.Version,
            // The publisher's single-file build of its rules; the modular source compiles about 20 times slower.
            new SchematronSource(
                EmbeddedResources.UriOf(Root + "schematron/EN16931-UBL-validation-preprocessed.sch"),
                new Dictionary<string, string>()),
            () => SchemaSet.LoadEmbedded(
                [Root + "xsd/common/UBL-xmldsig-core-schema-2.1.xsd"],
                Root + "xsd/maindoc/UBL-Invoice-2.1.xsd",
                Root + "xsd/maindoc/UBL-CreditNote-2.1.xsd"),
            CodeMap.SourceRuleIds,
            // Every document must be an Invoice or a CreditNote, which the schemas cover.
            rootsWithoutSchema: new HashSet<XmlQualifiedName>());
    }
}
