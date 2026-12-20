using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class ManualStepTests
{
    private static readonly Phrase Name = CoreTexts.Written.With(new TextValue("text", "SOC mailbox"));

    [TestMethod]
    public void A_manual_check_asks_a_person_sends_nothing_and_keeps_its_instructions_and_link()
    {
        ManualStep check = Check("Open the shared mailbox.\r\nReport anything not yet triaged.", new Uri("https://outlook.example/mail/soc"));

        Assert.AreEqual((StepKind.Manual, true, false, false), (check.Kind, check.AsksPerson, check.Changes, check.Records));
        Assert.IsEmpty(check.Plan);
        Assert.AreEqual("Open the shared mailbox.\nReport anything not yet triaged.", check.Instructions);
        Assert.AreEqual(new Uri("https://outlook.example/mail/soc"), check.Link);
        Assert.IsNull(Check().Link);
        Assert.IsFalse(FakeStep.Passing("hunt").AsksPerson);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("Open the mailbox.\u0007")]
    public void Instructions_that_are_blank_or_hold_a_control_character_are_refused(string instructions) =>
        Assert.ThrowsExactly<ArgumentException>(() => Check(instructions));

    [TestMethod]
    public void Instructions_of_up_to_2000_characters_are_taken_and_longer_ones_are_refused()
    {
        Assert.HasCount(ManualStep.LongestInstructions, Check(new string('a', ManualStep.LongestInstructions)).Instructions);
        Assert.ThrowsExactly<ArgumentException>(() => Check(new string('a', ManualStep.LongestInstructions + 1)));
    }

    [TestMethod]
    [DataRow("http://outlook.example/mail/soc")]
    [DataRow("https://avery:secret@outlook.example/mail/soc")]
    public void A_link_that_is_not_https_or_holds_a_name_is_refused(string link) =>
        Assert.ThrowsExactly<ArgumentException>(() => Check(link: new Uri(link)));

    [TestMethod]
    [DataRow(ManualVerdict.Done, "", "runbook.manual.done", "Done.", false, false)]
    [DataRow(ManualVerdict.Done, "  Two reports, both spam.\r\n", "written", "Two reports, both spam.", false, false)]
    [DataRow(ManualVerdict.Found, "A phishing report from finance, raised OPS-124.", "written", "A phishing report from finance, raised OPS-124.", true, false)]
    [DataRow(ManualVerdict.Skipped, "", "runbook.manual.skipped", "Skipped.", false, true)]
    [DataRow(ManualVerdict.Skipped, "Mailbox down.", "runbook.manual.skipped", "Skipped.", false, true)]
    public async Task The_answer_makes_the_outcome(ManualVerdict verdict, string note, string code, string summary, bool look, bool notNeeded)
    {
        ManualStep check = Check();
        Asker asker = new(_ => Task.FromResult(new ManualAnswer(verdict, note)));
        check.Asks = asker;

        StepOutcome outcome = await check.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((code, summary, look, notNeeded), (outcome.Summary.Code, outcome.Summary.ToString(), outcome.NeedsAttention, outcome.NotNeeded));
        Assert.IsNull(outcome.Table);
        Assert.IsEmpty(outcome.Facts);
        Assert.AreSame(check, asker.Asked);
    }

    // What a record writes as the person's note: their own words, never the app's Done. or Skipped.
    [TestMethod]
    public void The_note_is_the_persons_own_words_and_empty_for_the_apps()
    {
        Assert.AreEqual("Two reports, both spam.", ManualStep.NoteOf(ManualStep.Outcome(new ManualAnswer(ManualVerdict.Done, "Two reports, both spam."))));
        Assert.AreEqual("Raised OPS-124.", ManualStep.NoteOf(ManualStep.Outcome(new ManualAnswer(ManualVerdict.Found, "Raised OPS-124."))));
        Assert.AreEqual(string.Empty, ManualStep.NoteOf(ManualStep.Outcome(new ManualAnswer(ManualVerdict.Done))));
        Assert.AreEqual(string.Empty, ManualStep.NoteOf(ManualStep.Outcome(new ManualAnswer(ManualVerdict.Skipped, "Mailbox down."))));
        Assert.AreEqual(string.Empty, ManualStep.NoteOf(FakeStep.Outcome("hunt")));
        Assert.AreEqual(string.Empty, ManualStep.NoteOf(null));
    }

    [TestMethod]
    public async Task Stopping_the_run_stops_the_wait()
    {
        ManualStep check = Check();
        check.Asks = new Asker(stop =>
        {
            TaskCompletionSource<ManualAnswer> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = stop.Register(() => answer.TrySetCanceled(stop));
            return answer.Task;
        });
        using CancellationTokenSource stop = new();

        Task<StepOutcome> run = check.RunAsync(new Dictionary<string, StepOutcome>(), stop.Token);
        Assert.IsFalse(run.IsCompleted);
        await stop.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => run);
    }

    // A preview asks nobody and waits for nothing: it says a run asks here, and the steps after it
    // go on as they would after Done.
    [TestMethod]
    public async Task A_preview_asks_nobody_and_says_a_run_asks_here()
    {
        ManualStep check = Check();
        Asker asker = new(_ => throw new AssertFailedException("A preview asked."));
        check.Asks = asker;

        StepOutcome outcome = await check.PreviewAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((CoreTexts.ManualPreview.Id, true, false, false), (outcome.Summary.Code, outcome.Planned, outcome.NeedsAttention, outcome.NotNeeded));
        Assert.IsNull(asker.Asked);
    }

    [TestMethod]
    public async Task A_check_with_no_one_to_ask_fails() =>
        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Check().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

    private static ManualStep Check(string instructions = "Open the shared mailbox.", Uri? link = null) => new("mailbox", Name, Name, [], instructions, link);

    // Answers as the test says, and remembers what it was asked about.
    private sealed class Asker(Func<CancellationToken, Task<ManualAnswer>> answer) : IAsksPerson
    {
        public ManualStep? Asked { get; private set; }

        public Task<ManualAnswer> AskAsync(ManualStep check, CancellationToken cancellationToken)
        {
            Asked = check;
            return answer(cancellationToken);
        }
    }
}
