using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class RunHistoryTests : IDisposable
{
    private static readonly TextEntry Refused = new("test.history.refused", "Jira refused the comment on {key}.");
    private static readonly DateTimeOffset Morning = new(2026, 12, 16, 6, 30, 0, TimeSpan.Zero);

    private readonly string folder = Path.Join(Path.GetTempPath(), "ldo-history-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void A_record_keeps_each_steps_summary_and_a_failures_problem_text_only()
    {
        StepReport[] reports =
        [
            new("sign-in", StepState.Succeeded, FakeStep.Outcome("sign-in"), null, TimeSpan.FromSeconds(1)),
            new("jira", StepState.Failed, null, new ApiException(Refused.With(new TextValue("key", "SOC-1"))) { Api = "Jira", Status = 401 }, TimeSpan.FromSeconds(2)),
            new("hunt", StepState.Failed, null, new InvalidOperationException("a message that may hold anything"), TimeSpan.Zero),
            new("after", StepState.Skipped, null, null, TimeSpan.Zero),
            new("admins", StepState.Succeeded, FakeStep.Outcome("admins") with { NeedsAttention = true }, null, TimeSpan.Zero),
        ];

        RunRecord run = RunRecord.Of("daily", Morning.ToOffset(TimeSpan.FromHours(1)), TimeSpan.FromSeconds(3), again: false, reports);

        Assert.AreEqual(Morning, run.Started);
        Assert.AreEqual(TimeSpan.Zero, run.Started.Offset);
        Assert.AreEqual(FakeStep.Outcome("sign-in").Summary.ToString(), run.Steps[0].Summary);
        Assert.AreEqual("Jira refused the comment on SOC-1.", run.Steps[1].Problem);
        Assert.IsFalse(run.Steps[2].Problem!.Contains("may hold anything", StringComparison.Ordinal));
        Assert.AreEqual((2, false, 1), (run.Done, run.AllDone, run.ToLookAt));
        Assert.AreEqual("False False False False True", string.Join(' ', run.Steps.Select(step => step.NeedsAttention)));
        Assert.IsFalse(new RunRecord("daily", Morning, TimeSpan.Zero, false, []).AllDone);
        RunRecord withOff = new("daily", Morning, TimeSpan.Zero, false, [new StepRecord("pim", StepState.TurnedOff, null, null, TimeSpan.Zero), new StepRecord("hunt", StepState.Succeeded, "Found.", null, TimeSpan.Zero)]);
        Assert.AreEqual((true, 1, 1), (withOff.AllDone, withOff.Done, withOff.TurnedOff));
        Assert.IsFalse(new RunRecord("daily", Morning, TimeSpan.Zero, false, [new StepRecord("pim", StepState.TurnedOff, null, null, TimeSpan.Zero)]).AllDone);
        RunRecord withNotNeeded = new("daily", Morning, TimeSpan.Zero, false, [new StepRecord("alerts", StepState.Succeeded, "None.", null, TimeSpan.Zero), new StepRecord("deep", StepState.NotNeeded, null, null, TimeSpan.Zero), withOff.Steps[0]]);
        Assert.AreEqual((true, 1, 1, 1), (withNotNeeded.AllDone, withNotNeeded.NotNeeded, withNotNeeded.TurnedOff, withNotNeeded.ToRun));

        // A manual check skipped is not needed too, and the only one that says so itself.
        RunRecord withSkipped = withNotNeeded with { Steps = [.. withNotNeeded.Steps, new StepRecord("mailbox", StepState.NotNeeded, "Skipped.", null, TimeSpan.Zero)] };
        Assert.AreEqual((true, 2, 1, 1), (withSkipped.AllDone, withSkipped.NotNeeded, withSkipped.SkippedChecks, withSkipped.ToRun));
        Assert.AreEqual(0, withNotNeeded.SkippedChecks);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Runs_come_back_newest_first_and_only_the_last_thirty_are_kept(bool onDisk)
    {
        using RunHistory history = new(onDisk ? folder : null);
        for (int day = 0; day < RunHistory.Keep + 2; day++)
        {
            _ = await history.AddAsync(Run(Morning.AddDays(day)), CancellationToken.None);
        }

        IReadOnlyList<RunRecord> runs = await history.ReadAsync("daily", CancellationToken.None);

        Assert.HasCount(RunHistory.Keep, runs);
        Assert.AreEqual(Morning.AddDays(RunHistory.Keep + 1), runs[0].Started);
        Assert.AreEqual(Morning.AddDays(2), runs[^1].Started);
        Assert.IsEmpty(await history.ReadAsync("other", CancellationToken.None));
    }

    [TestMethod]
    public async Task A_run_read_back_from_its_file_is_the_run_that_was_kept()
    {
        RunRecord run = new("daily", Morning, TimeSpan.FromSeconds(4.25), Again: true,
        [
            new StepRecord("sign-in", StepState.Succeeded, "Signed in as Avery.", null, TimeSpan.FromSeconds(0.5)),
            new StepRecord("admins", StepState.Succeeded, "The query returned 1 result, expected none.", null, TimeSpan.FromSeconds(0.25), NeedsAttention: true),
            new StepRecord("jira", StepState.Failed, null, "Jira refused the comment.", TimeSpan.FromSeconds(1.125)),
            new StepRecord("record", StepState.Skipped, null, null, TimeSpan.Zero),
            new StepRecord("late", StepState.Waiting, null, null, TimeSpan.Zero),
            new StepRecord("busy", StepState.Running, null, null, TimeSpan.Zero),
            new StepRecord("halted", StepState.Stopped, null, null, TimeSpan.FromSeconds(2)),
            new StepRecord("pim", StepState.TurnedOff, null, null, TimeSpan.Zero),
            new StepRecord("deep", StepState.NotNeeded, null, null, TimeSpan.Zero),
        ]);
        using (RunHistory writer = new(folder))
        {
            _ = await writer.AddAsync(run, CancellationToken.None);
        }

        using RunHistory reader = new(folder);
        RunRecord back = (await reader.ReadAsync("daily", CancellationToken.None)).Single();

        Assert.AreEqual((run.RunbookId, run.Started, run.Took, run.Again), (back.RunbookId, back.Started, back.Took, back.Again));
        CollectionAssert.AreEqual(run.Steps.ToArray(), back.Steps.ToArray());
        Assert.IsFalse(Directory.EnumerateFiles(folder, "*.tmp").Any());
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("""{"runs":[{"took_seconds":1},{"started":"2026-12-16T06:30:00Z","took_seconds":-5,"steps":[{"id":"a","state":"exploded"},{"state":"failed"},{"id":"b","state":"failed","summary":""}]}]}""")]
    public async Task A_file_that_cannot_be_used_counts_for_no_more_than_it_can_say(string written)
    {
        _ = Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Join(folder, "daily.json"), written, Encoding.UTF8);
        using RunHistory history = new(folder);

        IReadOnlyList<RunRecord> runs = await history.ReadAsync("daily", CancellationToken.None);

        if (written.StartsWith('{'))
        {
            RunRecord only = runs.Single();
            Assert.AreEqual(TimeSpan.Zero, only.Took);
            Assert.AreEqual(new StepRecord("b", StepState.Failed, null, null, TimeSpan.Zero), only.Steps.Single());
        }
        else
        {
            Assert.IsEmpty(runs);
        }
    }

    [TestMethod]
    [DataRow("../settings")]
    [DataRow("Daily")]
    [DataRow("")]
    public async Task Only_an_id_the_settings_file_allows_becomes_a_files_name(string id)
    {
        using RunHistory history = new(folder);

        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() => history.ReadAsync(id, CancellationToken.None));
        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() => history.AddAsync(Run(Morning) with { RunbookId = id }, CancellationToken.None));
    }

    private static RunRecord Run(DateTimeOffset started) =>
        new("daily", started, TimeSpan.FromSeconds(2), false, [new StepRecord("sign-in", StepState.Succeeded, "Signed in.", null, TimeSpan.FromSeconds(1))]);
}
