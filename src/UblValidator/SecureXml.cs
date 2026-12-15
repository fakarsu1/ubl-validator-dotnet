using System.Xml;

namespace UblValidator;

/// <summary>
/// Reader settings for documents to validate, which may come from anyone: no DTDs, no external entities,
/// nothing fetched from anywhere.
/// </summary>
internal static class SecureXml
{
    public static XmlReaderSettings Settings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = false,
        CloseInput = false,
    };
}
