using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Incidents;

[TestClass]
public sealed class TriageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public TriageViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task Taking_an_incident_reads_it_first_sends_only_what_differs_and_a_second_time_sends_nothing()
    {
        IncidentsPageViewModel page = await Page();
        page.ChangeCommand.Execute(Row(page, "4127"));
        TriageViewModel triage = page.Triage!;
        Choose(triage, triage.Owners, "Me");
        Choose(triage, triage.Statuses, "In progress");
        triage.Comment = "Looking into it.";

        await triage.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(("Manage incident 4127: Multi-stage incident involving Initial access & Execution on one endpoint", TriageStage.Planned), (triage.Title, triage.Stage));
        Assert.AreEqual("Status: In progress  ·  Owner: avery.quinn@contoso.example  ·  New comment", triage.Lines.Single().What);
        Assert.AreEqual(("2 changes to apply.", "Apply 2 changes", true), (triage.Said, triage.SendText, triage.CanSend));
        Assert.IsEmpty(network.Incidents.Changes);

        await triage.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((TriageStage.Sent, "Applied 2 changes.", PageMark.Good), (triage.Stage, triage.Said, triage.Tone));
        Assert.AreEqual(("Updated.", LineTone.Done), (triage.Lines.Single().What, triage.Lines.Single().Tone));
        Assert.AreEqual(
            """4127 {"assignedTo":"avery.quinn@contoso.example","status":"inProgress"}|4127 comment Looking into it.""",
            string.Join('|', network.Incidents.Changes));
        Assert.AreEqual("avery.quinn@contoso.example", Row(page, "4127").Owner);

        // The same again changes nothing: the owner, the status and the comment are already there.
        page.CloseTriageCommand.Execute(null);
        page.ChangeCommand.Execute(Row(page, "4127"));
        TriageViewModel again = page.Triage!;
        Choose(again, again.Owners, "Me");
        Choose(again, again.Statuses, "In progress");
        again.Comment = "Looking into it.";
        await again.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(("No change needed.", "No changes needed: the selected incidents already match.", false), (again.Lines.Single().What, again.Said, again.CanSend));
        Assert.HasCount(2, network.Incidents.Changes);
        SpokenLines.AssertEachSaysWhatItIs(triage);
    }

    [TestMethod]
    public async Task Ticked_incidents_are_resolved_together_and_one_left_out_is_not_sent()
    {
        IncidentsPageViewModel page = await Page();
        foreach (string id in new[] { "4121", "4118", "4112" })
        {
            Row(page, id).IsTicked = true;
        }

        Assert.AreEqual((3, "Manage 3 incidents..."), (page.TickedCount, page.ChangeTickedText));
        page.ChangeTickedCommand.Execute(null);
        TriageViewModel triage = page.Triage!;
        Assert.IsFalse(page.ChangeTickedCommand.CanExecute(null));
        Choose(triage, triage.Statuses, "Resolved");
        Choose(triage, triage.Classifications, "Informational expected activity");
        Assert.AreEqual("Security testing,Line of business application,Confirmed activity,Other", string.Join(',', triage.Determinations.Select(choice => choice.Text)));
        Choose(triage, triage.Determinations, "Security testing");
        triage.ResolvingComment = "The red team exercise.";
        triage.AddTags = "Drill, drill";

        await triage.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual("3 changes to apply.", triage.Said);
        triage.LeaveOutCommand.Execute(triage.Lines.Single(line => line.Row.Id == "4118"));
        Assert.AreEqual(("2 changes to apply.", "Excluded."), (triage.Said, triage.Lines.Single(line => line.Row.Id == "4118").What));
        await triage.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(
            """4121 {"status":"resolved","classification":"informationalExpectedActivity","determination":"securityTesting","resolvingComment":"The red team exercise.","customTags":["Drill"]}""",
            network.Incidents.Changes[0]);
        Assert.AreEqual("4121 4112", string.Join(' ', network.Incidents.Changes.Select(change => change.Split(' ')[0])));
        Assert.AreEqual("Updated. Excluded. Updated.", string.Join(' ', triage.Lines.Select(line => line.What)));
        Assert.AreEqual(1, page.TickedCount);
    }

    [TestMethod]
    public async Task The_form_says_what_is_missing_before_anything_is_read()
    {
        IncidentsPageViewModel page = await Page();
        page.ChangeCommand.Execute(Row(page, "4127"));
        TriageViewModel triage = page.Triage!;

        await triage.ReviewCommand.ExecuteAsync(null);
        string nothing = triage.AskProblem;
        Choose(triage, triage.Owners, "Other user");
        await triage.ReviewCommand.ExecuteAsync(null);
        string noName = triage.AskProblem;
        triage.OwnerName = "sam.lee@contoso.example";
        Choose(triage, triage.Classifications, "True positive");
        await triage.ReviewCommand.ExecuteAsync(null);
        string noDetermination = triage.AskProblem;

        Assert.AreEqual("No changes selected. Set an owner, status, classification, tags or a comment.", nothing);
        Assert.AreEqual("Owner is required: enter a user name or choose another option.", noName);
        Assert.AreEqual("Select a determination that matches the classification.", noDetermination);
        Assert.AreEqual((TriageStage.Asking, true, false), (triage.Stage, triage.IsOwnerNamed, triage.IsResolving));
        Assert.IsEmpty(network.Incidents.Changes);
    }

    [TestMethod]
    public async Task A_refusal_says_which_permission_and_back_goes_to_the_form()
    {
        IncidentsPageViewModel page = await Page();
        network.Incidents.RefusesChanges = true;
        page.ChangeCommand.Execute(Row(page, "4126"));
        TriageViewModel triage = page.Triage!;
        triage.AddTags = "Spray";
        triage.Comment = "Seen.";
        await triage.ReviewCommand.ExecuteAsync(null);
        triage.BackCommand.Execute(null);
        Assert.AreEqual((TriageStage.Asking, string.Empty, string.Empty), (triage.Stage, triage.Said, triage.Lines[0].What));
        await triage.ReviewCommand.ExecuteAsync(null);

        await triage.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(("Applied 0 of 2 changes. One was rejected, so the rest weren't sent.", PageMark.Problem), (triage.Said, triage.Tone));
        Assert.AreEqual(LineTone.Problem, triage.Lines[0].Tone);
        Assert.StartsWith("Updating incidents requires SecurityIncident.ReadWrite.All", triage.Lines[0].Hint);
    }

    [TestMethod]
    public async Task A_plan_left_more_than_five_minutes_is_read_again_and_the_overlay_closes_only_when_idle()
    {
        IncidentsPageViewModel page = await Page();
        page.ChangeCommand.Execute(Row(page, "4127"));
        TriageViewModel triage = page.Triage!;
        Choose(triage, triage.Owners, "Unassigned");
        Choose(triage, triage.Statuses, "Active");
        await triage.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual("No changes needed: the selected incidents already match.", triage.Said);
        triage.BackCommand.Execute(null);
        Choose(triage, triage.Statuses, "In progress");
        await triage.ReviewCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(6));

        await triage.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(TriageStage.Asking, triage.Stage);
        Assert.StartsWith("This plan is more than five minutes old", triage.Said);
        Assert.IsEmpty(network.Incidents.Changes);
        page.CloseTriageCommand.Execute(null);
        Assert.IsFalse(page.HasTriage);
        page.UntickAllCommand.Execute(null);
    }

    private async Task<IncidentsPageViewModel> Page()
    {
        IncidentsPageViewModel page = new(sessions.For(DemoTenant.Profile), clock, _ => true);
        page.ChooseWindowCommand.Execute(page.Windows[0]);
        await page.RefreshCommand.ExecutionTask!;
        return page;
    }

    private static IncidentRowViewModel Row(IncidentsPageViewModel page, string id) => page.Rows.Single(row => row.Id == id);

    private static void Choose(TriageViewModel triage, IEnumerable<TriageChoice> row, string text) =>
        triage.ChooseCommand.Execute(row.Single(choice => choice.Text == text));
}
