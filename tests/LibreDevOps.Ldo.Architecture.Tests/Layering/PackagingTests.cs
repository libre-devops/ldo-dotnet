using System.Buffers.Binary;
using System.Xml.Linq;

namespace LibreDevOps.Ldo.Architecture.Tests.Layering;

/// <summary>Keeps the MSIX manifest in step with the app, the Store account and its logos.</summary>
[TestClass]
public sealed class PackagingTests
{
    private static readonly XNamespace Foundation = "http://schemas.microsoft.com/appx/manifest/foundation/windows10";
    private static readonly XNamespace Uap = "http://schemas.microsoft.com/appx/manifest/uap/windows10";
    private static readonly XNamespace Rescap = "http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities";

    private readonly string root = RepositoryRoot.Find();

    [TestMethod]
    public void The_package_is_the_store_accounts_and_its_version_is_left_for_the_build_to_fill_in()
    {
        XElement identity = Manifest().Root!.Element(Foundation + "Identity")!;

        Assert.AreEqual("CN=8B2E89E1-DDD2-4801-99E6-8E38BED46B19", (string?)identity.Attribute("Publisher"), "The Microsoft Store developer account's publisher ID.");
        Assert.AreEqual(("0.0.0.0", "x64"), ((string?)identity.Attribute("Version"), (string?)identity.Attribute("ProcessorArchitecture")));
        StringAssert.Contains(File.ReadAllText(Path.Join(root, "eng", "msix.ps1")), "Version=\")0\\.0\\.0\\.0", "msix.ps1 fills in the version the manifest leaves.");
    }

    [TestMethod]
    public void The_package_starts_the_apps_own_executable_with_the_persons_own_rights()
    {
        XElement application = Manifest().Root!.Element(Foundation + "Applications")!.Element(Foundation + "Application")!;
        string project = Path.Join(root, "src", "LibreDevOps.Ldo.Desktop", "LibreDevOps.Ldo.Desktop.csproj");

        Assert.IsNull(XDocument.Load(project).Descendants("AssemblyName").FirstOrDefault(), "The executable is named for the project.");
        Assert.AreEqual(("LibreDevOps.Ldo.Desktop.exe", "Windows.FullTrustApplication"), ((string?)application.Attribute("Executable"), (string?)application.Attribute("EntryPoint")));
        Assert.AreEqual("runFullTrust", string.Join(' ', Manifest().Root!.Element(Foundation + "Capabilities")!.Elements(Rescap + "Capability").Select(capability => (string?)capability.Attribute("Name"))));
    }

    [TestMethod]
    public void Every_logo_the_manifest_names_is_there_at_the_size_its_name_says()
    {
        XDocument manifest = Manifest();
        XElement visuals = manifest.Descendants(Uap + "VisualElements").Single();
        Dictionary<string, (int, int)> logos = new(StringComparer.Ordinal)
        {
            [manifest.Root!.Element(Foundation + "Properties")!.Element(Foundation + "Logo")!.Value] = (50, 50),
            [(string)visuals.Attribute("Square44x44Logo")!] = (44, 44),
            [(string)visuals.Attribute("Square150x150Logo")!] = (150, 150),
            [(string)visuals.Element(Uap + "DefaultTile")!.Attribute("Wide310x150Logo")!] = (310, 150),
        };

        foreach ((string logo, (int, int) size) in logos)
        {
            string path = Path.Join(root, "packaging", "msix", logo.Replace('\\', '/'));
            Assert.IsTrue(File.Exists(path), $"{logo} is not in packaging/msix: run just logos.");
            Assert.AreEqual(size, PngSize(path), logo);
        }
    }

    private XDocument Manifest() => XDocument.Load(Path.Join(root, "packaging", "msix", "AppxManifest.xml"));

    // A PNG's width and height are the first two numbers of its IHDR chunk, after the 8-byte signature and the chunk's length and type.
    private static (int Width, int Height) PngSize(string path)
    {
        byte[] head = File.ReadAllBytes(path)[..24];
        Assert.AreEqual("PNG", System.Text.Encoding.ASCII.GetString(head, 1, 3), $"{path} is not a PNG.");
        return (BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(20)));
    }
}
