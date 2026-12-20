using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class OwnRunbooksTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-own-{Guid.NewGuid():N}");

    private string File => Path.Join(folder, "settings", "my-runbooks.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void A_file_not_there_yet_holds_none_and_runbooks_kept_are_read_back()
    {
        OwnRunbookFile own = new(File);
        Assert.AreEqual((0, null), (own.Read().Runbooks.Count, own.Read().Problem));

        Assert.IsTrue(own.Keep([.. RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks))]));

        Assert.AreEqual("windows-11-daily-checks", own.Read().Runbooks.Single().Id);
        Assert.AreEqual(File, own.Where);
        Assert.StartsWith("{\n  \"version\": 1,\n  \"runbooks\": {", System.IO.File.ReadAllText(File).ReplaceLineEndings("\n"));
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
    }

    // The team runbook a copy came from is kept with it, so it can say when the team's has changed.
    [TestMethod]
    public void A_copy_kept_keeps_the_team_runbook_it_came_from()
    {
        RunbookSettings team = RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks)).Single();
        OwnRunbookFile own = new(File);

        Assert.IsTrue(own.Keep([team with { Id = "my-daily", CopiedFrom = CopiedFrom.Of(team) }]));

        Assert.AreEqual(CopiedFrom.Of(team), own.Read().Runbooks.Single().CopiedFrom);
    }

    [TestMethod]
    public void A_file_broken_by_hand_says_why_and_holds_none()
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, """{"runbooks": {"daily": {"name": "Daily", "steps": [{"id": "x", "kind": "nope"}]}}}""");

        OwnRunbooksRead read = new OwnRunbookFile(File).Read();

        Assert.IsEmpty(read.Runbooks);
        Assert.Contains("kind", read.Problem!.Text);
    }

    [TestMethod]
    public void A_file_that_cannot_be_written_says_so()
    {
        _ = Directory.CreateDirectory(File);

        Assert.IsFalse(new OwnRunbookFile(File).Keep([]));
    }

    [TestMethod]
    public void The_demos_are_kept_in_memory_and_can_be_made_to_fail()
    {
        OwnRunbooksInMemory own = new();
        Assert.IsTrue(own.Keep([.. RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks))]));
        own.Fails = true;

        Assert.IsFalse(own.Keep([]));
        Assert.HasCount(1, own.Read().Runbooks);
        Assert.AreEqual("memory", own.Where);
    }
}
