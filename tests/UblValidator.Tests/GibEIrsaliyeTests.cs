using Xunit;

namespace UblValidator.Tests;

public class GibEIrsaliyeTests
{
    // Written for this test with made-up parties: the GİB packages this library takes its rules from have no e-İrsaliye sample.
    private const string DespatchAdvice = """
        <DespatchAdvice xmlns="urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2"
            xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
            xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"
            xmlns:ext="urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2">
          <ext:UBLExtensions><ext:UBLExtension><ext:ExtensionContent><placeholder xmlns="urn:test"/></ext:ExtensionContent></ext:UBLExtension></ext:UBLExtensions>
          <cbc:UBLVersionID>2.1</cbc:UBLVersionID>
          <cbc:CustomizationID>TR1.2.1</cbc:CustomizationID>
          <cbc:ProfileID>TEMELIRSALIYE</cbc:ProfileID>
          <cbc:ID>ABC2026000000001</cbc:ID>
          <cbc:CopyIndicator>false</cbc:CopyIndicator>
          <cbc:UUID>0f8fad5b-d9cb-469f-a165-70867728950e</cbc:UUID>
          <cbc:IssueDate>2026-12-15</cbc:IssueDate>
          <cbc:IssueTime>10:00:00</cbc:IssueTime>
          <cbc:DespatchAdviceTypeCode>SEVK</cbc:DespatchAdviceTypeCode>
          <cac:Signature>
            <cbc:ID schemeID="VKN_TCKN">1111111111</cbc:ID>
            <cac:SignatoryParty>
              <cac:PartyIdentification><cbc:ID schemeID="VKN">1111111111</cbc:ID></cac:PartyIdentification>
              <cac:PostalAddress><cbc:CitySubdivisionName>Merkez</cbc:CitySubdivisionName><cbc:CityName>Ankara</cbc:CityName><cac:Country><cbc:Name>Türkiye</cbc:Name></cac:Country></cac:PostalAddress>
            </cac:SignatoryParty>
            <cac:DigitalSignatureAttachment><cac:ExternalReference><cbc:URI>#Signature</cbc:URI></cac:ExternalReference></cac:DigitalSignatureAttachment>
          </cac:Signature>
          <cac:DespatchSupplierParty>
            <cac:Party>
              <cac:PartyIdentification><cbc:ID schemeID="VKN">1111111111</cbc:ID></cac:PartyIdentification>
              <cac:PartyName><cbc:Name>Sender</cbc:Name></cac:PartyName>
              <cac:PostalAddress><cbc:CitySubdivisionName>Merkez</cbc:CitySubdivisionName><cbc:CityName>Ankara</cbc:CityName><cac:Country><cbc:Name>Türkiye</cbc:Name></cac:Country></cac:PostalAddress>
            </cac:Party>
          </cac:DespatchSupplierParty>
          <cac:DeliveryCustomerParty>
            <cac:Party>
              <cac:PartyIdentification><cbc:ID schemeID="VKN">2222222222</cbc:ID></cac:PartyIdentification>
              <cac:PartyName><cbc:Name>Receiver</cbc:Name></cac:PartyName>
              <cac:PostalAddress><cbc:CitySubdivisionName>Merkez</cbc:CitySubdivisionName><cbc:CityName>Ankara</cbc:CityName><cac:Country><cbc:Name>Türkiye</cbc:Name></cac:Country></cac:PostalAddress>
            </cac:Party>
          </cac:DeliveryCustomerParty>
          <cac:Shipment>
            <cbc:ID>1</cbc:ID>
            <cac:ShipmentStage>
              <cac:TransportMeans><cac:RoadTransport><cbc:LicensePlateID schemeID="PLAKA">06ABC123</cbc:LicensePlateID></cac:RoadTransport></cac:TransportMeans>
              <cac:DriverPerson><cbc:FirstName>Test</cbc:FirstName><cbc:FamilyName>Driver</cbc:FamilyName><cbc:NationalityID>11111111111</cbc:NationalityID></cac:DriverPerson>
            </cac:ShipmentStage>
            <cac:Delivery>
              <cac:DeliveryAddress><cbc:CitySubdivisionName>Merkez</cbc:CitySubdivisionName><cbc:CityName>Ankara</cbc:CityName><cbc:PostalZone>06100</cbc:PostalZone><cac:Country><cbc:Name>Türkiye</cbc:Name></cac:Country></cac:DeliveryAddress>
              <cac:Despatch><cbc:ActualDespatchDate>2026-12-15</cbc:ActualDespatchDate><cbc:ActualDespatchTime>11:00:00</cbc:ActualDespatchTime></cac:Despatch>
            </cac:Delivery>
          </cac:Shipment>
          <cac:DespatchLine>
            <cbc:ID>1</cbc:ID>
            <cbc:DeliveredQuantity unitCode="C62">1</cbc:DeliveredQuantity>
            <cac:OrderLineReference><cbc:LineID>1</cbc:LineID></cac:OrderLineReference>
            <cac:Item><cbc:Name>Item</cbc:Name></cac:Item>
          </cac:DespatchLine>
        </DespatchAdvice>
        """;

    private static ValidationReport Validate(string xml)
    {
        using var stream = Samples.FromString(xml);
        return new UblDocumentValidator().Validate(stream, RuleSet.GibEIrsaliye, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Valid_despatch_advice_passes()
    {
        var report = Validate(DespatchAdvice);

        Assert.True(report.IsValid, string.Join("\n", report.Issues.Select(i => i.Message)));
        Assert.True(report.SchemaChecked);
        Assert.True(report.SchematronChecked);
        Assert.Equal("GIB UBL-TR e-İrsaliye", report.RuleSetName);
        Assert.Equal(RuleSet.GibEFatura.Version, report.RuleSetVersion);
    }

    [Fact]
    public void Broken_despatch_rule_is_reported_with_its_code()
    {
        var report = Validate(DespatchAdvice.Replace(">TEMELIRSALIYE<", ">TICARIFATURA<", StringComparison.Ordinal));

        var issue = Assert.Single(report.Issues);
        Assert.Contains("ProfileIDTypeDespatchAdvice", issue.Message, StringComparison.Ordinal);
        Assert.True(issue.IsMapped);
    }

    [Fact]
    public void E_Irsaliye_and_e_Fatura_share_one_compilation()
    {
        Assert.Same(RuleSet.GibEFatura.Schematron, RuleSet.GibEIrsaliye.Schematron);
        Assert.Same(RuleSet.GibEFatura.Schemas, RuleSet.GibEIrsaliye.Schemas);
    }
}
