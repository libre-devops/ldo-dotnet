using LibreDevOps.Ldo.App.Alerts;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Alerts;

[TestClass]
public sealed class AlertsPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];

    public AlertsPageViewModelTests()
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
    public async Task A_read_shows_the_open_alerts_of_the_week_newest_first_and_marks_the_rail_for_a_high_one()
    {
        AlertsPageViewModel page = Page();
        Assert.AreEqual(("Read the alerts raised lately.", false), (page.CountText, page.HasRows));

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("da4127-2 da4127-1 da4118-1 da4112-1", Ids(page));
        Assert.AreEqual("5 alerts raised in the last 7 days, 4 open. 4 shown.", page.CountText);
        AlertsRow first = new(page.Rows[1]);
        Assert.AreEqual(("HIGH", "High", "New", "Incident 4127", "38 min ago"), (first.Severity, first.SeverityText, first.Status, first.Incident, first.Raised));
        Assert.AreEqual("lt-con-0142.contoso.example", page.Rows[1].Device);
        Assert.AreEqual("Execution · EDR", page.Rows[1].Caption);
        Assert.AreEqual("Antivirus", page.Rows[2].Caption.Split(" · ")[1]);
        Assert.AreEqual((PageMark.Attention, "1 open high-severity alert"), (page.Mark, page.MarkText));
        Assert.IsFalse(page.HasWarning);
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task Resolved_ones_a_severity_and_words_typed_narrow_what_is_shown_without_reading_again()
    {
        AlertsPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);
        int asked = network.Asked.Count;

        page.IncludeResolved = true;
        Assert.AreEqual("da4127-2 da4127-1 da4118-1 da4112-1 da4109-1", Ids(page));
        page.ChooseSeverityCommand.Execute(page.Severities[2]);
        Assert.AreEqual("da4127-1 da4109-1", Ids(page));
        page.ChooseSeverityCommand.Execute(page.Severities[0]);
        page.FilterText = "t1059 powershell";
        Assert.AreEqual("da4127-1 da4112-1", Ids(page));
        page.FilterText = "ws-con-0019";
        Assert.AreEqual("da4118-1", Ids(page));
        Assert.AreEqual("5 alerts raised in the last 7 days, 4 open. 1 shown.", page.CountText);
        Assert.AreEqual(asked, network.Asked.Count);
    }

    [TestMethod]
    public async Task Another_window_reads_again()
    {
        AlertsPageViewModel page = Page();
        page.IncludeResolved = true;

        await page.ChooseWindowCommand.ExecuteAsync(page.Windows[2]);

        Assert.AreEqual("5 alerts raised in the last 30 days, 4 open. 5 shown.", page.CountText);
        Assert.AreEqual("False False True", string.Join(' ', page.Windows.Select(choice => choice.IsChosen)));
        await page.ChooseWindowCommand.ExecuteAsync(page.Windows[2]);
        Assert.HasCount(1, network.Asked, "Choosing the window already chosen does not read again.");
    }

    [TestMethod]
    public async Task An_alert_chosen_shows_the_rest_of_it_and_its_id_copies()
    {
        AlertsPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        page.IncludeResolved = true;
        await page.ReadCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows[4]);

        AlertRowViewModel chosen = page.Selected!;
        Assert.AreEqual("Ransomware behaviour was detected in the file system", chosen.Title);
        Assert.AreEqual(
            "Status Resolved|Device lt-con-0087.contoso.example|Incident 4109|Category Ransomware|Raised by EDR|Techniques T1486|Classification TruePositive|Determination Malware|Assigned to avery.quinn@contoso.example|Raised 2026-12-13 09:30|Last activity 2026-12-13 09:29|Alert ID da4109-1",
            string.Join('|', chosen.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        page.CopyIdCommand.Execute(null);
        Assert.AreEqual(("da4109-1", "Alert ID copied."), (copied.Single(), toasts.Single().Text));

        page.FilterText = "ws-con-0019";
        Assert.IsFalse(page.HasSelected, "An alert no longer shown is no longer chosen.");
        page.FilterText = string.Empty;
        page.ChooseCommand.Execute(page.Rows[0]);
        page.ChooseCommand.Execute(page.Rows[0]);
        Assert.IsNull(page.Selected);
    }

    [TestMethod]
    public async Task A_refusal_is_said_with_what_reading_alerts_needs()
    {
        network.Defender.RefusesReads = true;
        AlertsPageViewModel page = Page();

        await page.ReadCommand.ExecuteAsync(null);

        Assert.Contains("Security Reader", page.WarningText);
        Assert.AreEqual((false, false), (page.HasRows, page.IsLoading));
    }

    [TestMethod]
    public void The_palette_offers_a_read()
    {
        AlertsPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Read the alerts Defender for Endpoint raised lately", "Alerts", page.ReadCommand), (item.Name, item.Detail, item.Action));
    }

    private static string Ids(AlertsPageViewModel page) => string.Join(' ', page.Rows.Select(row => row.Id));

    // Opened from a runbook's alerts check: set as the check was, with nothing typed, and read again.
    [TestMethod]
    public async Task Opened_from_an_alerts_check_it_is_set_as_the_check_was_and_reads_again()
    {
        AlertsPageViewModel page = Page();
        page.FilterText = "words from before";
        AlertsStep step = new("alerts", Words, Words, sessions.For(DemoTenant.Profile).Alerts, [], HuntWindow.LastHour, "high", openOnly: false);

        page.Follow(step);
        await page.ReadCommand.ExecutionTask!;

        Assert.AreEqual((1, DefenderSeverity.Rank("High"), true, string.Empty), (Chosen(page.Windows), Chosen(page.Severities), page.IncludeResolved, page.FilterText));
        Assert.IsTrue(page.Rows.All(row => DefenderSeverity.Rank(row.Severity) >= DefenderSeverity.Rank("High")));
        Assert.IsTrue(page.HasRows);
    }

    // A page has no window narrower than a day nor a floor lower than medium: it takes the next wider.
    [TestMethod]
    [DataRow(HuntWindow.LastMonth, "low", 30, -1)]
    [DataRow(HuntWindow.LastWeek, null, 7, -1)]
    [DataRow(HuntWindow.LastDay, "medium", 1, 2)]
    [DataRow(HuntWindow.LastDay, "critical", 1, 3)]
    public void Opened_from_a_check_it_never_shows_less_than_the_check_read(HuntWindow window, string? severity, int days, int floor)
    {
        AlertsPageViewModel page = Page();

        page.Follow(new AlertsStep("alerts", Words, Words, sessions.For(DemoTenant.Profile).Alerts, [], window, severity));

        Assert.AreEqual((days, floor, false), (Chosen(page.Windows), Chosen(page.Severities), page.IncludeResolved));
    }

    [TestMethod]
    public void A_step_of_another_kind_changes_nothing_and_reads_nothing()
    {
        AlertsPageViewModel page = Page();
        page.FilterText = "kept";

        page.Follow(FakeStep.Passing("a"));

        Assert.AreEqual((7, "kept"), (Chosen(page.Windows), page.FilterText));
        Assert.IsEmpty(network.Asked);
    }

    private static readonly Phrase Words = new(new TextEntry("test.words", "Alerts"), []);

    private static int Chosen(IReadOnlyList<Choice> choices) => choices.Single(choice => choice.IsChosen).Value;

    private AlertsPageViewModel Page() => new(sessions.For(DemoTenant.Profile), clock, text =>
    {
        copied.Add(text);
        return true;
    });

    private sealed record AlertsRow(string Severity, string SeverityText, string Status, string Incident, string Raised)
    {
        public AlertsRow(AlertRowViewModel row)
            : this(row.Severity, row.SeverityText, row.StatusText, row.IncidentText, row.RaisedText)
        {
        }
    }
}
