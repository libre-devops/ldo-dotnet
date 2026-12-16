using System.Text.Json;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Architecture.Tests.Layering;

[TestClass]
public sealed partial class SolutionTests
{
    // The tests that draw the window, and those that drive the app with the mouse and keyboard.
    private static readonly string[] WindowsOnly =
    [
        "tests/LibreDevOps.Ldo.Desktop.Tests/LibreDevOps.Ldo.Desktop.Tests.csproj",
        "tests/LibreDevOps.Ldo.Desktop.UiTests/LibreDevOps.Ldo.Desktop.UiTests.csproj",
    ];

    [TestMethod]
    public void Every_project_is_in_the_solution_and_the_filter_is_right()
    {
        string root = RepositoryRoot.Find();
        string[] folders = ["src", "tests"];
        List<string> onDisk = [];
        foreach (string folder in folders)
        {
            foreach (string file in Directory.EnumerateFiles(Path.Join(root, folder), "*.csproj", SearchOption.AllDirectories))
            {
                onDisk.Add(Path.GetRelativePath(root, file).Replace('\\', '/'));
            }
        }

        List<string> inSolution = [];
        foreach (Match match in ProjectPath().Matches(File.ReadAllText(Path.Join(root, "LibreDevOps.Ldo.slnx"))))
        {
            inSolution.Add(match.Groups[1].Value);
        }

        List<string> inFilter = [];
        using (JsonDocument filter = JsonDocument.Parse(File.ReadAllText(Path.Join(root, "LibreDevOps.Ldo.Linux.slnf"))))
        {
            foreach (JsonElement project in filter.RootElement.GetProperty("solution").GetProperty("projects").EnumerateArray())
            {
                inFilter.Add(project.GetString()!);
            }
        }

        List<string> expectedInFilter = [.. onDisk];
        _ = expectedInFilter.RemoveAll(WindowsOnly.Contains);

        Assert.AreEqual(Sorted(onDisk), Sorted(inSolution), "The solution and the project files on disk differ.");
        Assert.AreEqual(Sorted(expectedInFilter), Sorted(inFilter), "The Linux filter is not the solution without the Windows-only tests.");
    }

    private static string Sorted(List<string> paths)
    {
        paths.Sort(StringComparer.Ordinal);
        return string.Join('\n', paths);
    }

    [GeneratedRegex("<Project Path=\"([^\"]+)\"")]
    private static partial Regex ProjectPath();
}
