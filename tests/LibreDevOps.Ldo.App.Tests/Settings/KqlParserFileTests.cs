using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class KqlParserFileTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-kql-{Guid.NewGuid():N}");

    private string File => Path.Join(folder, "settings", "kql-parser.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void Off_until_kept_on_then_read_back_and_the_folder_is_made_for_it()
    {
        Assert.IsFalse(KqlParserFile.Read(File));

        Assert.IsTrue(KqlParserFile.Keep(File, on: true));
        Assert.IsTrue(KqlParserFile.Read(File));
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
        StringAssert.Contains(System.IO.File.ReadAllText(File), "\"microsoft_kql_parser\": true", StringComparison.Ordinal);

        Assert.IsTrue(KqlParserFile.Keep(File, on: false));
        Assert.IsFalse(KqlParserFile.Read(File));
    }

    // Only a plain true turns it on: the person has to have chosen it.
    [TestMethod]
    [DataRow("not json")]
    [DataRow("[true]")]
    [DataRow("""{"microsoft_kql_parser":"true"}""")]
    [DataRow("""{"microsoft_kql_parser":1}""")]
    [DataRow("{}")]
    public void A_file_not_understood_leaves_it_off(string text)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, text);

        Assert.IsFalse(KqlParserFile.Read(File));
    }

    [TestMethod]
    public void A_file_that_cannot_be_written_is_not_kept()
    {
        // A folder where the file should be: neither the move nor the write can put a file there.
        _ = Directory.CreateDirectory(File);

        Assert.IsFalse(KqlParserFile.Keep(File, on: true));
        Assert.IsFalse(KqlParserFile.Read(File));
    }
}
