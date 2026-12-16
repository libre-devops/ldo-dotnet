using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimRequestViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(PimPages.Morning);
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public PimRequestViewModelTests()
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
    public async Task An_activation_is_checked_reviewed_sent_and_the_page_read_again()
    {
        PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Global Reader");
        Assert.AreEqual(("Activate Global Reader", "on Directory"), (request.Title, request.Where));

        await request.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual("An activation says why.", request.ReasonError);
        Assert.AreEqual(RequestStage.Asking, request.Stage);

        request.Reason = "Incident 42";
        request.Duration = "2h";
        await request.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(string.Empty, request.ReasonError);
        Assert.AreEqual(RequestStage.Planned, request.Stage);
        Assert.AreEqual("Global Reader: Activate for 2h", Line(request));
        Assert.AreEqual("1 to change, 0 as asked already", request.Summary);
        Assert.IsTrue(request.SendCommand.CanExecute(null));

        await request.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(RequestStage.Sent, request.Stage);
        Assert.AreEqual("Sent once. Your roles have been read again.", request.Note);
        Assert.AreEqual("Global Reader: Done", Line(request));
        Assert.AreEqual(LineTone.Done, request.Lines[0].Tone);
        Assert.Contains("PIM answered Provisioned", request.Lines[0].Notes);
        Assert.AreEqual(PimRowState.Active, page.Rows.Single(row => row.Role == "Global Reader").State);
    }

    [TestMethod]
    public async Task A_role_that_wants_approval_says_who_approves_and_then_waits()
    {
        PimPageViewModel page = await PageAsync();
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        PimRequestViewModel request = Open(page, "Security Administrator");
        request.Reason = "Incident 42";

        await request.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual("Security Administrator: Activate for 4h, the longest it allows", Line(request));
        Assert.Contains("Security Administrator needs approval by Contoso Security Leads, bbbbbbbb-0000-0000-0000-000000000002: the request waits for it.", request.Lines[0].Notes);

        await request.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(("Security Administrator: Sent: waiting for approval", LineTone.Waiting), (Line(request), request.Lines[0].Tone));
        Assert.AreEqual(("Security Administrator: Sent: waiting for approval", false), (toasts.Single().Text, toasts.Single().IsFailure));
        Assert.AreEqual(PimRowState.Waiting, page.Rows.Single(row => row.Role == "Security Administrator").State);
    }

    [TestMethod]
    public async Task A_deactivation_takes_no_fields_and_an_answer_of_revoked_is_done()
    {
        PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Security Reader");

        await request.ReviewCommand.ExecuteAsync(null);
        await request.SendCommand.ExecuteAsync(null);

        Assert.IsFalse(request.IsActivation);
        Assert.AreEqual("Security Reader: Done", Line(request));
        Assert.Contains("PIM answered Revoked", request.Lines[0].Notes);
        Assert.AreEqual(PimRowState.Eligible, page.Rows.Single(row => row.Role == "Security Reader").State);
    }

    [TestMethod]
    public async Task A_role_that_cannot_be_planned_says_why_and_cannot_be_sent()
    {
        PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Contributor");
        request.Reason = "Deploy";

        await request.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(("Contributor: Contributor wants a ticket.", LineTone.Problem), (Line(request), request.Lines[0].Tone));
        Assert.Contains("Give its number.", request.Lines[0].Notes);
        Assert.IsFalse(request.SendCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task Changing_what_is_asked_puts_the_plan_away()
    {
        PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Global Reader");
        request.Reason = "Incident 42";
        await request.ReviewCommand.ExecuteAsync(null);

        request.Ticket = "INC-7";

        Assert.AreEqual(RequestStage.Asking, request.Stage);
        Assert.IsEmpty(request.Lines);
        Assert.AreEqual(string.Empty, request.Summary);
        Assert.IsFalse(request.SendCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task A_plan_more_than_five_minutes_old_is_reviewed_again_rather_than_sent()
    {
        PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Global Reader");
        request.Reason = "Incident 42";
        await request.ReviewCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(6));

        await request.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(RequestStage.Asking, request.Stage);
        Assert.AreEqual("This plan is more than five minutes old. Review it again before sending.", request.Note);
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.AreEqual(PimRowState.Eligible, page.Rows.Single(row => row.Role == "Global Reader").State);
    }

    [TestMethod]
    public async Task Each_field_shows_its_own_problem()
    {
        PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Global Reader");
        request.Reason = "ok";
        request.Duration = "8";
        request.TicketSystem = "ServiceNow";

        await request.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(string.Empty, request.ReasonError);
        Assert.AreNotEqual(string.Empty, request.DurationError);
        Assert.AreNotEqual(string.Empty, request.SystemError);
        Assert.AreEqual(string.Empty, request.TicketError);
        Assert.IsEmpty(request.Lines);
    }

    [TestMethod]
    public async Task The_busy_words_follow_the_stage()
    {
        PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Global Reader");

        request.Stage = RequestStage.Reading;
        string reading = request.BusyText;
        request.Stage = RequestStage.Sending;

        Assert.AreEqual(("Reading what the change needs", "Sending", true), (reading, request.BusyText, request.IsBusy));
        Assert.IsFalse(request.CanEdit);
    }

    private async Task<PimPageViewModel> PageAsync()
    {
        PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        await page.RefreshCommand.ExecuteAsync(null);
        return page;
    }

    private static PimRequestViewModel Open(PimPageViewModel page, string role)
    {
        page.ActCommand.Execute(page.Rows.First(row => row.Role == role));
        return page.Request!;
    }

    private static string Line(PimRequestViewModel request) => $"{request.Lines.Single().Name}: {request.Lines.Single().What}";
}
