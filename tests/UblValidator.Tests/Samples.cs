using System.Text;

namespace UblValidator.Tests;

internal static class Samples
{
    private static string Directory => Path.Combine(AppContext.BaseDirectory, "Samples", "Gib");

    public static FileStream Open(string name) => File.OpenRead(Path.Combine(Directory, name));

    public static string Read(string name) => File.ReadAllText(Path.Combine(Directory, name));

    public static MemoryStream FromString(string xml) => new(Encoding.UTF8.GetBytes(xml));
}
