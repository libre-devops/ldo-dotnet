using LibreDevOps.Ldo.App.Builder;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class ImportedFileTests
{
    private readonly string folder = Directory.CreateTempSubdirectory("ldo-imported-").FullName;

    [TestCleanup]
    public void Clean() => Directory.Delete(folder, recursive: true);

    [TestMethod]
    public void A_file_is_read_whole()
    {
        string path = Path.Join(folder, "runbook.json");
        File.WriteAllText(path, "{ }");

        Assert.AreEqual(("{ }", null), ImportedFile.Read(path));
    }

    [TestMethod]
    public void A_file_over_a_megabyte_is_refused_unread()
    {
        string path = Path.Join(folder, "huge.json");
        using (FileStream file = File.Create(path))
        {
            file.SetLength(ImportedFile.MaxBytes + 1);
        }

        Assert.AreEqual((null, "huge.json is larger than a runbook can be (1 MB), so it was not read."), ImportedFile.Read(path));
    }

    [TestMethod]
    public void A_file_not_there_says_it_could_not_be_read()
    {
        (string? text, string? problem) = ImportedFile.Read(Path.Join(folder, "gone.json"));

        Assert.IsNull(text);
        Assert.StartsWith("gone.json could not be read: ", problem);
    }

    [TestMethod]
    public void It_needs_a_path() =>
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => ImportedFile.Read(null!));
}
