using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class RailFileTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-rail-{Guid.NewGuid():N}");

    private string File => Path.Join(folder, "settings", "rail.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void A_layout_kept_is_read_back_and_the_folder_is_made_for_it()
    {
        Assert.AreSame(RailLayout.Empty, RailFile.Read(File));
        RailLayout layout = RailLayout.Empty.Pin("runs/a").MoveTo("runs/b", "Weekly").Toggle(RailLayout.TeamKey);

        Assert.IsTrue(RailFile.Keep(File, layout));
        RailLayout read = RailFile.Read(File);

        Assert.AreEqual(("runs/a", "Weekly:runs/b", "team"), (string.Join(' ', read.Pinned), string.Join(' ', read.Folders.Select(each => $"{each.Name}:{string.Join(',', each.Pages)}")), string.Join(' ', read.Closed)));
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
        Assert.ThrowsExactly<ArgumentNullException>(() => RailFile.Keep(File, null!));
    }

    [TestMethod]
    [DataRow("not json", DisplayName = "not JSON")]
    [DataRow("[1, 2]", DisplayName = "not an object")]
    [DataRow("{}", DisplayName = "an empty object")]
    public void A_file_that_cannot_be_used_is_an_empty_layout(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, text);

        RailLayout read = RailFile.Read(File);

        Assert.AreEqual(0, read.Pinned.Count + read.Folders.Count + read.Closed.Count);
    }

    [TestMethod]
    public void What_in_a_file_cannot_be_used_is_left_out_and_the_rest_is_kept()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, """
            {"version": 1, "pinned": ["runs/a", 7, "", "runs/a", "runs/b"],
             "folders": [{"name": " Weekly ", "pages": ["runs/c", null]}, {"name": "weekly"}, {"name": ""}, {"pages": ["runs/d"]}, "x",
                         {"name": "Daily", "pages": "runs/e"}],
             "closed": "team"}
            """);

        RailLayout read = RailFile.Read(File);

        Assert.AreEqual("runs/a runs/b", string.Join(' ', read.Pinned));
        Assert.AreEqual("Weekly:runs/c Daily:", string.Join(' ', read.Folders.Select(each => $"{each.Name}:{string.Join(',', each.Pages)}")));
        Assert.IsEmpty(read.Closed);
    }

    [TestMethod]
    public void A_file_that_cannot_be_written_is_not_kept()
    {
        Directory.CreateDirectory(File);

        Assert.IsFalse(RailFile.Keep(File, RailLayout.Empty.Pin("runs/a")));
    }
}
