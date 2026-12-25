using System.Buffers.Binary;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace LibreDevOps.Ldo.Architecture.Tests.Layering;

/// <summary>Keeps the MSIX manifest in step with the app, the Store account and its logos.</summary>
[TestClass]
public sealed class PackagingTests
{
    private static readonly XNamespace Foundation = "http://schemas.microsoft.com/appx/manifest/foundation/windows10";
    private static readonly XNamespace Uap = "http://schemas.microsoft.com/appx/manifest/uap/windows10";
    private static readonly XNamespace Rescap = "http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities";

    // The taskbar logo's two forms at each size: on a plate, and unplated.
    private static readonly string[] Forms = [string.Empty, "_altform-unplated"];
    private static readonly int[] TargetSizes = [16, 24, 32, 48, 256];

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

    // Given only the 44 logo, the taskbar draws it on a square of the person's accent colour, which
    // shows at the band's rounded corners; an unplated logo for its size is drawn as it is. Windows
    // finds those through the package's resource index, which MakeAppx doesn't make.
    [TestMethod]
    public void The_taskbar_logo_is_there_unplated_at_each_size_and_the_package_indexes_it()
    {
        string assets = Path.Join(root, "packaging", "msix", "Assets");
        foreach (int size in TargetSizes)
        {
            foreach (string form in Forms)
            {
                string path = Path.Join(assets, $"Square44x44Logo.targetsize-{size}{form}.png");
                Assert.IsTrue(File.Exists(path), $"{Path.GetFileName(path)} is not in packaging/msix/Assets: run just logos.");
            }
        }

        foreach (string path in Directory.GetFiles(assets, "Square44x44Logo.targetsize-*.png"))
        {
            int size = int.Parse(Regex.Match(Path.GetFileName(path), @"targetsize-(?<size>\d+)").Groups["size"].Value, CultureInfo.InvariantCulture);
            Assert.AreEqual((size, size), PngSize(path), Path.GetFileName(path));
        }

        string pack = File.ReadAllText(Path.Join(root, "eng", "msix.ps1"));
        StringAssert.Contains(pack, "& $makepri new /pr $logos", StringComparison.Ordinal);
        StringAssert.Contains(pack, "/of (Join-Path $layout 'resources.pri')", StringComparison.Ordinal);
        StringAssert.Contains(pack, "-notmatch 'unplated'", StringComparison.Ordinal);
    }

    [TestMethod]
    public void The_release_attests_the_zip_it_packs_and_names_it_as_the_readme_does()
    {
        string workflow = File.ReadAllText(Path.Join(root, ".github", "workflows", "release.yml"));
        string packed = Regex.Match(workflow, @"zip -qr ""\.\./dist/(?<name>[a-z0-9-]+)-\$\{TAG#v\}-win-x64\.zip""").Groups["name"].Value;

        Assert.AreNotEqual(string.Empty, packed, "The release packs a zip named for the app and the tag.");
        Assert.AreEqual(packed, Regex.Match(workflow, @"subject-path: dist/(?<name>[a-z0-9-]+)-\*\.zip").Groups["name"].Value, "The provenance is for the zip the release packs.");
        foreach (Match note in Regex.Matches(workflow, @"(?<name>[a-z0-9-]+)-\$\{version\}-win-x64\.zip"))
        {
            Assert.AreEqual(packed, note.Groups["name"].Value, "The release's notes name the zip it packs.");
        }

        StringAssert.Contains(File.ReadAllText(Path.Join(root, "README.md")), $"`{packed}-<version>-win-x64.zip`", "The README names the zip a release holds.");
    }

    [TestMethod]
    public void The_store_step_logs_verbosely_only_with_the_upload_signature_hidden()
    {
        string[] lines = File.ReadAllLines(Path.Join(root, ".github", "workflows", "release.yml"));
        int publish = Array.FindIndex(lines, line => line.Contains("msstore publish", StringComparison.Ordinal));

        Assert.IsGreaterThanOrEqualTo(0, publish, "The release sends its package with msstore publish.");
        if (lines[publish].Contains("--verbose", StringComparison.Ordinal))
        {
            // The verbose log holds the package's upload address, and a release's log is public.
            StringAssert.Contains(lines[publish + 1], """-replace '(?i)(\bsig=)""", "Each line of the verbose log passes the filter hiding sig= values.");
            StringAssert.Contains(lines[publish + 2], "if ($LASTEXITCODE -ne 0) { throw", "The tool's exit code is checked after the filter.");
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
