using LibreDevOps.Ldo.App.Cases;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Cases;

[TestClass]
public sealed class CasesPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];
    private readonly Opener opener = new();

    public CasesPageViewModelTests()
    {
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task The_cases_are_read_from_graphs_beta_latest_changed_first_with_those_past_their_service_level_marked()
    {
        CasesPageViewModel page = Page();
        Assert.AreEqual("Not loaded yet.", page.CountText);

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("GET graph.microsoft.com/beta/security/caseManagement/cases?%24top=100", network.Asked.Single());
        Assert.AreEqual("6 cases: 4 from incidents, 2 created manually. SLAs: 1 breached, 1 at risk. 6 shown.", page.CountText);
        Assert.AreEqual(
            "Multi-stage incident involving Initial access & Execution on one endpoint|Suspicious inbox forwarding rule|Password spray against several accounts|Phishing campaign against finance|Ransomware behaviour was blocked on one endpoint|Quarterly review of privileged roles",
            string.Join('|', page.Rows.Select(row => row.Name)));
        Assert.AreEqual(
            "At risk: 22 min left|On track: 19 h 0 min left|Breached 1 h 10 min ago|On track: 21 h 0 min left|Met|-",
            string.Join('|', page.Rows.Select(row => row.SlaText)));
        Assert.AreEqual("RISK OK BREACHED OK DONE NONE", string.Join(' ', page.Rows.Select(row => row.SlaKey)));
        Assert.AreEqual(("Incident 4127  ·  High", "Unassigned", true), (page.Rows[0].Subline, page.Rows[0].AssignedText, page.Rows[0].IsUnassigned));
        Assert.AreEqual(("Manual  ·  High", "jordan.blake@contoso.example"), (page.Rows[3].Subline, page.Rows[3].AssignedText));
        Assert.AreEqual((PageMark.Attention, "1 case with a breached SLA"), (page.Mark, page.MarkText));
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task A_choice_and_words_narrow_the_cases()
    {
        CasesPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("4127 4126", Shown(page, 1));
        Assert.AreEqual("4127 4126", Shown(page, 2));
        Assert.AreEqual("4127 4124 4126 4109", Shown(page, 3));
        Assert.AreEqual("Manual Manual", Shown(page, 4));
        page.ChooseShowCommand.Execute(null);
        page.ChooseShowCommand.Execute(page.Shows[4]);
        Assert.AreEqual("Manual Manual", string.Join(' ', page.Rows.Select(row => row.KindText)), "Choosing nothing, or the choice already made, changes nothing.");

        page.ChooseShowCommand.Execute(page.Shows[0]);
        page.FilterText = "jordan finance";
        Assert.AreEqual("Phishing campaign against finance", page.Rows.Single().Name);
        page.FilterText = "nothing like it";
        Assert.IsFalse(page.HasRows);
    }

    [TestMethod]
    public async Task A_case_chosen_reads_its_tasks_still_to_do_first_and_its_activity_newest_first()
    {
        CasesPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);

        await page.ChooseCommand.ExecuteAsync(page.Rows[0]);

        Assert.AreEqual(
            "Graph tasks activities",
            "Graph " + string.Join(' ', network.Asked.Skip(1).Select(asked => asked[(asked.LastIndexOf('/') + 1)..])));
        Assert.AreEqual(
            "ID 6f1c2a40-4127-4b8e-9d3a-c0de00004127|Type Incident 4127|Status Triage|Severity High|Assigned to Unassigned|Alerts 2 of 2 active|Impacted assets 3|Created 2026-12-16 08:52 by Microsoft Defender XDR|Last modified 2026-12-16 09:18 by morgan.lee@contoso.example",
            string.Join('|', page.Selected!.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual("High severity: contain in 1 hour At risk: 22 min left", string.Join('|', page.Selected.Slas.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(
            "Isolate lt-con-0142:In progress|Find where 203.0.113.66 was seen:New|Reset morgan.lee's password:New|Confirm what ran on lt-con-0142:Completed",
            string.Join('|', page.Tasks.Select(task => $"{task.Title}:{task.StatusText}")));
        Assert.AreEqual("Contain  ·  Critical  ·  morgan.lee@contoso.example  ·  2026-12-16 09:52", page.Tasks[0].Subline);
        Assert.AreEqual("1 of 4 completed", page.TasksText);
        Assert.AreEqual(
            "True Isolating now. The script only ran once, from Downloads.|False morgan.lee@contoso.example: Update|True Taking this one.|False Microsoft Defender XDR: Create",
            string.Join('|', page.Activity.Select(each => $"{each.IsComment} {each.Text}")));
        Assert.AreEqual(("12 min ago", false), (page.Activity[0].WhenText, page.IsReadingCase));
    }

    [TestMethod]
    public async Task An_incidents_case_opens_in_the_portal_and_a_persons_case_cannot_and_its_id_is_copied()
    {
        CasesPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        await page.ReadCommand.ExecuteAsync(null);
        await page.ChooseCommand.ExecuteAsync(page.Rows[0]);

        page.OpenInPortalCommand.Execute(null);
        opener.Works = false;
        page.OpenInPortalCommand.Execute(null);
        page.CopyIdCommand.Execute(null);

        Assert.AreEqual("https://security.microsoft.com/incidents/4127?tid=00000000-0000-0000-0000-00000000c0de", opener.Opened[0].AbsoluteUri);
        Assert.AreEqual("6f1c2a40-4127-4b8e-9d3a-c0de00004127", copied.Single());
        Assert.AreEqual("Couldn't open the Defender portal.:True|Case ID copied.:False", string.Join('|', toasts.Select(note => $"{note.Text}:{note.IsFailure}")));
        await page.ChooseCommand.ExecuteAsync(page.Rows[3]);
        Assert.IsFalse(page.OpenInPortalCommand.CanExecute(null));
        Assert.AreEqual(
            "ID a7d93e11-0001-4c55-8f20-5e1f0000a001|Type Manual|Status Open|Priority High|Assigned to jordan.blake@contoso.example|Due date 2026-12-18 09:30|Created 2026-12-15 06:30 by jordan.blake@contoso.example|Last modified 2026-12-16 06:30 by jordan.blake@contoso.example",
            string.Join('|', page.Selected!.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        await page.ChooseCommand.ExecuteAsync(page.Rows[3]);
        Assert.IsNull(page.Selected, "Choosing the case again closes it.");
    }

    [TestMethod]
    public async Task A_closed_incidents_verdict_shows_and_a_case_with_no_tasks_says_so()
    {
        CasesPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);

        await page.ChooseCommand.ExecuteAsync(page.Rows.Single(row => row.Case.IncidentId == 4109));
        Assert.Contains("Classification truePositive, malware", string.Join('|', page.Selected!.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(("No tasks.", 1), (page.TasksText, page.Activity.Count));

        await page.ChooseCommand.ExecuteAsync(page.Rows.Single(row => row.Name.StartsWith("Quarterly", StringComparison.Ordinal)));
        Assert.IsFalse(page.Selected!.HasSlas);
    }

    [TestMethod]
    public async Task A_case_that_cannot_be_read_says_why_and_a_read_that_comes_back_late_is_let_go()
    {
        CasesPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);
        CaseRowViewModel gone = new(SecurityCase.Read(System.Text.Json.JsonDocument.Parse("""{"id": "0000-gone", "displayName": "Gone"}""").RootElement), clock.GetUtcNow(), TimeZoneInfo.Utc);

        await page.ChooseCommand.ExecuteAsync(gone);
        Assert.IsTrue(page.HasCaseWarning);
        Assert.Contains("The case was not found.", page.CaseWarningText);

        Task first = page.ChooseCommand.ExecuteAsync(gone);
        Task second = page.ChooseCommand.ExecuteAsync(page.Rows[3]);
        await Task.WhenAll(first, second);
        Assert.AreEqual(("Phishing campaign against finance", false, 3), (page.Selected?.Name, page.HasCaseWarning, page.Tasks.Count));
    }

    [TestMethod]
    public void Without_a_browser_there_is_no_open_and_the_palette_reads_the_cases()
    {
        CasesPageViewModel page = new(sessions.For(DemoTenant.Profile), clock, _ => false);

        PaletteItem item = page.PaletteActions.Single();

        Assert.IsFalse(page.CanOpenPortal);
        Assert.AreEqual(("Load cases", "Cases", page, page.ReadCommand), (item.Name, item.Detail, item.Page, item.Action));
    }

    private static string Shown(CasesPageViewModel page, int choice)
    {
        page.ChooseShowCommand.Execute(page.Shows[choice]);
        return string.Join(' ', page.Rows.Select(row => row.Case.IncidentId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? row.KindText));
    }

    private CasesPageViewModel Page() => new(
        sessions.For(DemoTenant.Profile),
        clock,
        text =>
        {
            copied.Add(text);
            return true;
        },
        opener);

    private sealed class Opener : ILinkOpener
    {
        public List<Uri> Opened { get; } = [];

        public bool Works { get; set; } = true;

        public bool Open(Uri address)
        {
            Opened.Add(address);
            return Works;
        }
    }
}
