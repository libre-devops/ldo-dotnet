using LibreDevOps.Ldo.App.Indicators;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Indicators;

[TestClass]
public sealed class IndicatorsPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];

    public IndicatorsPageViewModelTests()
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
    public async Task A_read_shows_every_indicator_newest_first_and_marks_the_rail_for_one_expiring_soon()
    {
        IndicatorsPageViewModel page = Page();
        Assert.AreEqual(("Read the tenant's custom indicators.", false), (page.CountText, page.HasRows));

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("9002 9001 9003 9006 9004 9005 9007", Ids(page));
        Assert.AreEqual("7 indicators: 3 block, 2 allow, 1 expired. 7 shown.", page.CountText);
        IndicatorRowViewModel address = page.Rows[0];
        Assert.AreEqual(("203.0.113.66", "IP address", "Block", "BLOCK", "In 30 d"), (address.Value, address.TypeText, address.ActionText, address.ActionKey, address.ExpiresText));
        Assert.AreEqual("High · Avery Quinn", address.Caption);
        Assert.AreEqual(("In 4 d", "SOON"), (page.Rows[2].ExpiresText, page.Rows[2].ExpiryKey));
        Assert.AreEqual(("Expired 10 d ago", "EXPIRED"), (page.Rows[4].ExpiresText, page.Rows[4].ExpiryKey));
        Assert.AreEqual(("Never", "ALLOW"), (page.Rows[5].ExpiresText, page.Rows[5].ActionKey));
        Assert.AreEqual((PageMark.Attention, "1 indicator expires within a week"), (page.Mark, page.MarkText));
        Assert.AreEqual("GET api.securitycenter.microsoft.com/api/indicators", network.Asked.Single());
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task A_type_and_words_typed_narrow_what_is_shown_without_reading_again()
    {
        IndicatorsPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);

        page.ChooseTypeCommand.Execute(page.Types[1]);
        Assert.AreEqual("9001 9006", Ids(page));
        page.ChooseTypeCommand.Execute(page.Types[1]);
        Assert.AreEqual("True", page.Types[1].IsChosen.ToString(), "Choosing the type already chosen keeps it.");
        page.ChooseTypeCommand.Execute(page.Types[3]);
        Assert.AreEqual("9003 9007", Ids(page));
        page.ChooseTypeCommand.Execute(page.Types[0]);
        page.FilterText = "avery";
        Assert.AreEqual("9002 9001", Ids(page));
        page.FilterText = "partner allow";
        Assert.AreEqual("9007", Ids(page));
        Assert.AreEqual("7 indicators: 3 block, 2 allow, 1 expired. 1 shown.", page.CountText);
        page.ChooseTypeCommand.Execute(null);
        Assert.HasCount(1, network.Asked);
    }

    [TestMethod]
    public async Task An_indicator_chosen_shows_the_rest_of_it_and_its_value_copies()
    {
        IndicatorsPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        await page.ReadCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows[2]);

        Assert.AreEqual(
            "Type Domain|Action Warn|Severity Medium|Alerts No alert|Applies to Laptops|Application -|Description A phishing domain dressed as the tenant's sign-in page.|Recommended Report it if you entered a password.|Created 2026-12-10 09:30 by Morgan Lee|Last changed 2026-12-15 09:30 by Morgan Lee|Expires 2026-12-20 09:30|Indicator ID 9003",
            string.Join('|', page.Selected!.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        page.CopyValueCommand.Execute(null);
        Assert.AreEqual(("login-contoso.example.net", "Indicator value copied."), (copied.Single(), toasts.Single().Text));

        page.FilterText = "partner";
        Assert.IsFalse(page.HasSelected, "An indicator no longer shown is no longer chosen.");
        page.CopyValueCommand.Execute(null);
        Assert.HasCount(1, copied);
        page.ChooseCommand.Execute(page.Rows[0]);
        page.ChooseCommand.Execute(page.Rows[0]);
        Assert.IsNull(page.Selected);
    }

    [TestMethod]
    public async Task A_value_that_will_not_copy_says_so()
    {
        IndicatorsPageViewModel page = new(sessions.For(DemoTenant.Profile), clock, _ => false);
        page.Toasted += (_, note) => toasts.Add(note);
        await page.ReadCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows[0]);

        page.CopyValueCommand.Execute(null);

        Assert.IsTrue(toasts.Single().IsFailure);
    }

    [TestMethod]
    public async Task A_refusal_is_said_with_what_listing_indicators_needs()
    {
        network.Defender.RefusesIndicators = true;
        IndicatorsPageViewModel page = Page();

        await page.ReadCommand.ExecuteAsync(null);

        Assert.Contains("Ti.ReadWrite", page.WarningText);
        Assert.AreEqual((false, false, PageMark.None), (page.HasRows, page.IsLoading, page.Mark));
    }

    [TestMethod]
    public void The_palette_offers_a_read()
    {
        IndicatorsPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Read the custom indicators in Defender for Endpoint", "Indicators", page.ReadCommand), (item.Name, item.Detail, item.Action));
    }

    private static string Ids(IndicatorsPageViewModel page) => string.Join(' ', page.Rows.Select(row => row.Id));

    private IndicatorsPageViewModel Page() => new(sessions.For(DemoTenant.Profile), clock, text =>
    {
        copied.Add(text);
        return true;
    });
}
