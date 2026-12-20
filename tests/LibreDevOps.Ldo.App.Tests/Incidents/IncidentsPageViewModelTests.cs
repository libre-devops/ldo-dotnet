using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Incidents;

[TestClass]
public sealed class IncidentsPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];
    private bool clipboardBusy;

    public IncidentsPageViewModelTests()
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
    public async Task Nothing_is_read_until_asked_then_the_weeks_open_incidents_come_most_severe_first_and_mark_the_rail()
    {
        IncidentsPageViewModel page = Page();
        Assert.AreEqual(("incidents", "Incidents", "Not loaded yet.", PageMark.None, HuntWindow.LastWeek), (page.Id, page.Name, page.CountText, page.Mark, page.Window));
        Assert.IsEmpty(network.Asked);

        await page.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual(
            "4127|High|Active|Unassigned|38 min ago / 4126|High|Active|Unassigned|2 h 10 min ago / 4124|Medium|In progress|avery.quinn@contoso.example|5 h 0 min ago / 4121|Medium|Active|Unassigned|9 h 0 min ago / 4118|Low|Active|jordan.blake@contoso.example|20 h 0 min ago / 4112|Informational|Active|Unassigned|2 d ago",
            string.Join(" / ", page.Rows.Select(row => string.Join('|', row.Id, row.SeverityText, row.StatusText, row.Owner, row.RaisedText))));
        Assert.AreEqual(("6 open incidents created in the last 7 days.", PageMark.Attention, "2 open high-severity incidents"), (page.CountText, page.Mark, page.MarkText));
        Assert.AreEqual("High 2|Medium 2|Low 1|Informational 1", string.Join('|', page.Severities.Select(chip => chip.Text)));
        Assert.AreEqual("Endpoint 3  ·  Cloud Apps 1  ·  Office 365 1  ·  Sentinel 1", page.SourcesText);
        Assert.AreEqual(("Endpoint", "high"), (page.Rows[0].SourcesText, page.Rows[0].Severity));
        Assert.IsTrue(page.HasRows);
        Assert.IsFalse(page.IsFiltered || page.HasWarning || page.IsLoading);
        Assert.HasCount(1, network.Asked);
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task The_chips_and_the_filter_narrow_what_was_read_without_reading_again()
    {
        IncidentsPageViewModel page = Page();
        await page.RefreshCommand.ExecuteAsync(null);

        page.Severities[0].IsOn = false;
        Assert.AreEqual(("4124 4121 4118 4112", "Showing 4 of 6", true), (Ids(page), page.ShownText, page.IsFiltered));

        page.Severities[0].IsOn = true;
        page.FilterText = "MORGAN";
        Assert.AreEqual("4127 4126", Ids(page));

        page.FilterText = "lt-con-0087";
        Assert.AreEqual("4112", Ids(page));

        page.FilterText = "BEC";
        Assert.AreEqual("4124", Ids(page));

        page.ClearFiltersCommand.Execute(null);
        Assert.AreEqual(("4127 4126 4124 4121 4118 4112", false), (Ids(page), page.IsFiltered));
        Assert.HasCount(1, network.Asked);
    }

    [TestMethod]
    public async Task Choosing_a_window_or_every_status_reads_again()
    {
        IncidentsPageViewModel page = Page();
        await page.RefreshCommand.ExecuteAsync(null);

        page.ChooseWindowCommand.Execute(page.Windows.Single(choice => choice.Window == HuntWindow.LastDay));
        await WaitAsync(page);
        Assert.AreEqual(("4127 4126 4124 4121 4118", "5 open incidents created in the last 24 hours."), (Ids(page), page.CountText));

        page.OpenOnly = false;
        await WaitAsync(page);
        page.ChooseWindowCommand.Execute(page.Windows.Single(choice => choice.Window == HuntWindow.LastWeek));
        await WaitAsync(page);

        Assert.AreEqual(("4127 4126 4109 4124 4121 4101 4118 4112", "8 incidents created in the last 7 days."), (Ids(page), page.CountText));
        Assert.AreEqual("Show incidents created in the last 7 days", page.Windows.Single(choice => choice.IsChosen).Tip);
        Assert.AreEqual("30d 7d 24h", string.Join(' ', page.Windows.Select(choice => choice.Text)));
    }

    [TestMethod]
    public async Task An_incident_chosen_shows_its_alerts_and_what_they_name_stays_chosen_across_a_refresh_and_a_second_click_closes_it()
    {
        IncidentsPageViewModel page = Page();
        page.OpenOnly = false;
        await WaitAsync(page);

        page.ChooseCommand.Execute(page.Rows.Single(row => row.Id == "4109"));
        await page.RefreshCommand.ExecuteAsync(null);

        IncidentRowViewModel chosen = page.Selected!;
        Assert.AreEqual(("4109", "Resolved", true), (chosen.Id, chosen.StatusText, page.HasSelected));
        Assert.AreEqual(
            "ID 4109|Severity High|Status Resolved|Owner avery.quinn@contoso.example|Created 2026-12-13 09:30|Last updated 2026-12-14 09:30|Classification True positive|Determination Malware|Service sources Endpoint|Devices lt-con-0087.contoso.example|Users jordan.blake@contoso.example|Tags -|Resolving comment The device was isolated and rebuilt.",
            string.Join('|', chosen.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        IncidentAlertViewModel alert = chosen.Alerts.Single();
        Assert.AreEqual(("Ransomware behaviour was detected in the file system", "Endpoint, High, 2026-12-13 09:30", "lt-con-0087.contoso.example, jordan.blake@contoso.example"), (alert.Title, alert.Line, alert.Named));
        Assert.IsTrue(chosen.HasLink && alert.HasNamed);
        Assert.IsFalse(chosen.HasComments);

        page.ChooseCommand.Execute(chosen);
        Assert.IsFalse(page.HasSelected);
    }

    [TestMethod]
    public async Task The_portal_link_is_copied_and_a_busy_clipboard_is_said_to_be()
    {
        IncidentsPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        await page.RefreshCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows[0]);

        page.CopyLinkCommand.Execute(null);
        clipboardBusy = true;
        page.CopyLinkCommand.Execute(page.Rows[1]);

        Assert.AreEqual($"https://security.microsoft.com/incidents/4127?tid={DemoTenant.TenantId}", copied.Single());
        Assert.AreEqual(("Link to incident 4127 copied.", false), (toasts[0].Text, toasts[0].IsFailure));
        Assert.IsTrue(toasts[1].IsFailure);
    }

    [TestMethod]
    public async Task A_queue_that_cannot_be_read_says_why_and_what_to_do_and_a_later_read_clears_it()
    {
        IncidentsPageViewModel page = Page();
        network.Incidents.RefusesReads = true;

        await page.RefreshCommand.ExecuteAsync(null);
        Assert.IsTrue(page.HasWarning);
        Assert.StartsWith("Couldn't load incidents: ", page.WarningText);
        Assert.Contains("SecurityIncident.Read.All", page.WarningText);

        network.Incidents.RefusesReads = false;
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.AreEqual((false, true, PageMark.Attention), (page.HasWarning, page.HasRows, page.Mark));
    }

    [TestMethod]
    public void The_palette_reads_the_queue()
    {
        IncidentsPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();
        Assert.AreEqual(("Refresh incidents", page.RefreshCommand), (item.Name, item.Action));
    }

    // Opened from a runbook's incidents check: set as the check was, with nothing typed, and read again once.
    [TestMethod]
    public async Task Opened_from_an_incidents_check_it_is_set_as_the_check_was_and_reads_again_once()
    {
        IncidentsPageViewModel page = Page();
        page.FilterText = "words from before";
        IncidentsStep step = new("incidents", Words, Words, sessions.For(DemoTenant.Profile).Incidents, clock, [], HuntWindow.LastHour, "medium", openOnly: false);

        page.Follow(step);
        await page.RefreshCommand.ExecutionTask!;

        Assert.AreEqual((HuntWindow.LastDay, false, string.Empty), (page.Window, page.OpenOnly, page.FilterText));
        Assert.AreEqual("high medium", string.Join(' ', page.Severities.Where(chip => chip.IsOn).Select(chip => chip.Severity)));
        Assert.HasCount(1, network.Asked);
        Assert.IsTrue(page.Rows.All(row => row.SeverityText is "High" or "Medium"));
    }

    [TestMethod]
    public async Task Opened_from_a_check_of_every_severity_shows_them_all_and_reads_again_though_nothing_else_changed()
    {
        IncidentsPageViewModel page = Page();
        page.Severities[0].IsOn = false;

        page.Follow(new IncidentsStep("incidents", Words, Words, sessions.For(DemoTenant.Profile).Incidents, clock, [], HuntWindow.LastWeek));
        await page.RefreshCommand.ExecutionTask!;

        Assert.IsTrue(page.Severities.All(chip => chip.IsOn));
        Assert.AreEqual((HuntWindow.LastWeek, true), (page.Window, page.OpenOnly));
        Assert.HasCount(1, network.Asked);
        page.Follow(FakeStep.Passing("a"));
        Assert.HasCount(1, network.Asked, "A step of another kind reads nothing.");
    }

    private static readonly Phrase Words = new(new TextEntry("test.words", "Incidents"), []);

    private IncidentsPageViewModel Page() => new(sessions.For(DemoTenant.Profile), clock, Copy);

    private bool Copy(string text)
    {
        if (clipboardBusy)
        {
            return false;
        }

        copied.Add(text);
        return true;
    }

    private static string Ids(IncidentsPageViewModel page) => string.Join(' ', page.Rows.Select(row => row.Id));

    // The read a chip starts runs on: it is waited for here.
    private static async Task WaitAsync(IncidentsPageViewModel page)
    {
        if (page.RefreshCommand.ExecutionTask is { } reading)
        {
            await reading;
        }
    }
}
