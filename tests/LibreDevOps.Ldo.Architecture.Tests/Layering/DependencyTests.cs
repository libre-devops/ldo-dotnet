using System.Text.Json;

namespace LibreDevOps.Ldo.Architecture.Tests.Layering;

/// <summary>Keeps the packages that are allowed in the UI tests alone out of everything else.</summary>
[TestClass]
public sealed class DependencyTests
{
    // Axe.Windows, Microsoft's accessibility rules, brings it; nothing that ships may use it.
    private const string Banned = "Newtonsoft.Json";
    private const string UiTests = "tests/LibreDevOps.Ldo.Desktop.UiTests/packages.lock.json";

    private readonly string root = RepositoryRoot.Find();

    [TestMethod]
    public void Newtonsoft_json_is_in_the_ui_tests_alone_which_never_ship()
    {
        List<string> holding = [];
        foreach (string file in Directory.EnumerateFiles(root, "packages.lock.json", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if ((relative.StartsWith("src/", StringComparison.Ordinal) || relative.StartsWith("tests/", StringComparison.Ordinal)) && Packages(file).Contains(Banned))
            {
                holding.Add(relative);
            }
        }

        CollectionAssert.AreEqual(new[] { UiTests }, holding, $"{Banned} reached more than the UI tests.");
    }

    // Every package a lock file names, in every framework and runtime.
    private static HashSet<string> Packages(string file)
    {
        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
        using JsonDocument lockFile = JsonDocument.Parse(File.ReadAllText(file));
        foreach (JsonProperty target in lockFile.RootElement.GetProperty("dependencies").EnumerateObject())
        {
            foreach (JsonProperty package in target.Value.EnumerateObject())
            {
                _ = names.Add(package.Name);
            }
        }

        return names;
    }
}
