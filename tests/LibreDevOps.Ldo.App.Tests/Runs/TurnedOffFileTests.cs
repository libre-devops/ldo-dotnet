using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class TurnedOffFileTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-off-{Guid.NewGuid():N}");

    private string File => Path.Join(folder, "local", "steps-off.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void Steps_turned_off_are_kept_runbook_by_runbook_and_read_back()
    {
        Assert.IsEmpty(TurnedOffFile.Read(File, "daily"));

        Assert.IsTrue(TurnedOffFile.Keep(File, "daily", ["pim", "jira"]));
        Assert.IsTrue(TurnedOffFile.Keep(File, "weekly", ["sign-in"]));

        Assert.AreEqual("jira pim", string.Join(' ', TurnedOffFile.Read(File, "daily").Order(StringComparer.Ordinal)));
        Assert.AreEqual("sign-in", TurnedOffFile.Read(File, "weekly").Single());
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));

        // Turning everything back on leaves the runbook out of the file.
        Assert.IsTrue(TurnedOffFile.Keep(File, "daily", []));
        Assert.IsEmpty(TurnedOffFile.Read(File, "daily"));
        Assert.DoesNotContain("daily", System.IO.File.ReadAllText(File));
        Assert.HasCount(1, TurnedOffFile.Read(File, "weekly"));
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("[1, 2]")]
    [DataRow("""{"runbooks":["daily"]}""")]
    [DataRow("""{"runbooks":{"daily":"pim"}}""")]
    [DataRow("""{"runbooks":{"daily":[1, true]}}""")]
    public void A_file_that_says_nothing_usable_turns_nothing_off(string text)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, text);

        Assert.IsEmpty(TurnedOffFile.Read(File, "daily"));
    }

    [TestMethod]
    public void Steps_that_cannot_be_written_are_not_kept_and_nothing_is_thrown()
    {
        // A file stands where the folder should be.
        _ = Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(Path.Join(folder, "local"), "in the way");

        Assert.IsFalse(TurnedOffFile.Keep(File, "daily", ["pim"]));
    }
}
