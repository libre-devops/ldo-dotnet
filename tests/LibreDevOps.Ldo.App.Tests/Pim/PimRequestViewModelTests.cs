using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimRequestViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(PimPages.Morning);
    private readonly DemoNetwork network;
    private readonly PoliciesRefused transport;
    private readonly ProfileSessions sessions;

    public PimRequestViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        transport = new PoliciesRefused(network);
        sessions = new ProfileSessions(new EngineParts { Clock = clock, Transport = transport, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/test" });
    }

    public void Dispose()
    {
        sessions.Dispose();
        transport.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task A_role_activated_here_is_said_to_end_ten_minutes_before_it_does_and_the_rail_shows_it()
    {
        using PimPageViewModel page = await PageAsync();
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        PimRequestViewModel request = Open(page, "Global Reader");
        (request.Reason, request.Duration) = ("Incident 42", "2h");
        await request.ReviewCommand.ExecuteAsync(null);
        await request.SendCommand.ExecuteAsync(null);
        toasts.Clear();
        Assert.AreEqual(PageMark.None, page.Mark);

        clock.Advance(TimeSpan.FromMinutes(110));

        ToastEventArgs soon = toasts.Single();
        Assert.StartsWith("Global Reader (Entra) expires at ", soon.Text);
        Assert.Contains("in 10 min", soon.Text);
        Assert.IsFalse(soon.IsFailure);
        Assert.AreEqual(PageMark.Attention, page.Mark);
        Assert.StartsWith("Global Reader expires at ", page.MarkText);

        clock.Advance(TimeSpan.FromMinutes(10));
        Assert.StartsWith("Global Reader (Entra) expired at ", toasts[^1].Text);
        Assert.AreEqual((PageMark.None, string.Empty), (page.Mark, page.MarkText));

        page.Dispose();
        clock.Advance(TimeSpan.FromHours(1));
        Assert.HasCount(2, toasts);
        SpokenLines.AssertEachSaysWhatItIs(request);
    }

    [TestMethod]
    public async Task An_activation_is_checked_reviewed_sent_and_the_page_read_again()
    {
        using PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Global Reader");
        Assert.AreEqual(("Activate Global Reader", "on Directory"), (request.Title, request.Where));

        await request.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual("Reason is required.", request.ReasonError);
        Assert.AreEqual(RequestStage.Asking, request.Stage);

        request.Reason = "Incident 42";
        request.Duration = "2h";
        await request.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(string.Empty, request.ReasonError);
        Assert.AreEqual(RequestStage.Planned, request.Stage);
        Assert.AreEqual("Global Reader: Activate for 2h", Line(request));
        Assert.AreEqual("1 to change, 0 already done", request.Summary);
        Assert.IsTrue(request.SendCommand.CanExecute(null));

        await request.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(RequestStage.Sent, request.Stage);
        Assert.AreEqual("Sent. Roles refreshed.", request.Note);
        Assert.AreEqual("Global Reader: Succeeded", Line(request));
        Assert.AreEqual(LineTone.Done, request.Lines[0].Tone);
        Assert.Contains("PIM status: Provisioned", request.Lines[0].Notes);
        Assert.AreEqual(PimRowState.Active, page.Rows.Single(row => row.Role == "Global Reader").State);
    }

    [TestMethod]
    public async Task A_role_that_wants_approval_says_who_approves_and_then_waits()
    {
        using PimPageViewModel page = await PageAsync();
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        PimRequestViewModel request = Open(page, "Security Administrator");
        request.Reason = "Incident 42";

        await request.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual("Security Administrator: Activate for 4h (maximum)", Line(request));
        Assert.Contains("Security Administrator requires approval from Contoso Security Leads, bbbbbbbb-0000-0000-0000-000000000002. The request stays pending until approved.", request.Lines[0].Notes);

        await request.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(("Security Administrator: Pending approval", LineTone.Waiting), (Line(request), request.Lines[0].Tone));
        Assert.AreEqual(("Security Administrator: Pending approval", false), (toasts.Single().Text, toasts.Single().IsFailure));
        Assert.AreEqual(PimRowState.Waiting, page.Rows.Single(row => row.Role == "Security Administrator").State);
    }

    [TestMethod]
    public async Task A_deactivation_takes_no_fields_and_an_answer_of_revoked_is_done()
    {
        using PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Security Reader");

        await request.ReviewCommand.ExecuteAsync(null);
        await request.SendCommand.ExecuteAsync(null);

        Assert.IsFalse(request.IsActivation);
        Assert.AreEqual("Security Reader: Succeeded", Line(request));
        Assert.Contains("PIM status: Revoked", request.Lines[0].Notes);
        Assert.AreEqual(PimRowState.Eligible, page.Rows.Single(row => row.Role == "Security Reader").State);
    }

    [TestMethod]
    public async Task A_role_that_cannot_be_planned_says_why_and_cannot_be_sent()
    {
        using PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Contributor");
        request.Reason = "Deploy";

        await request.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(("Contributor: Contributor requires ticket information.", LineTone.Problem), (Line(request), request.Lines[0].Tone));
        Assert.Contains("Enter the ticket number.", request.Lines[0].Notes);
        Assert.IsFalse(request.SendCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task Changing_what_is_asked_puts_the_plan_away()
    {
        using PimPageViewModel page = await PageAsync();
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
        using PimPageViewModel page = await PageAsync();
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
    public async Task The_duration_is_chosen_on_a_slider_up_to_the_longest_the_role_allows()
    {
        using PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Unread(page, "Global Reader");
        Assert.AreEqual((true, "Reading what the roles allow..."), (request.IsReadingLimits, request.DurationShown));
        Assert.IsFalse(request.CanSlide);

        await request.ReadLimitsCommand.ExecuteAsync(null);

        Assert.AreEqual((true, false, true), (request.HasSlider, request.TypesDuration, request.CanSlide));
        Assert.AreEqual((30d, 30d, 480d, 480d), (PimRequestViewModel.LeastMinutes, PimRequestViewModel.StepMinutes, request.MostMinutes, request.Minutes));
        Assert.AreEqual(("8h, the longest allowed", string.Empty), (request.DurationShown, request.Duration));
        Assert.IsFalse(request.NeedsTicket, "Global Reader's settings want no ticket, so its fields do not show.");

        request.Minutes = 150;
        Assert.AreEqual(("2h 30m", "PT2H30M"), (request.DurationShown, request.Duration));
        request.Reason = "Incident 42";
        await request.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual("Global Reader: Activate for 2h 30m", Line(request));

        request.Minutes = 480;
        Assert.AreEqual((string.Empty, RequestStage.Asking), (request.Duration, request.Stage), "The top asks for the longest, and a move puts the plan away.");
        SpokenLines.AssertEachSaysWhatItIs(request);
    }

    [TestMethod]
    public async Task A_role_that_wants_a_ticket_shows_the_tickets_fields_and_its_own_longest()
    {
        using PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "User Administrator");

        await request.ReadLimitsCommand.ExecutionTask!;

        Assert.AreEqual((true, 120d, "2h, the longest allowed"), (request.NeedsTicket, request.MostMinutes, request.DurationShown));
    }

    [TestMethod]
    public async Task Ticked_roles_slide_up_to_the_shortest_of_their_longest_and_the_top_asks_each_for_its_own()
    {
        using PimPageViewModel page = await PageAsync();
        page.Rows.First(row => row.Role == "Global Reader").IsTicked = true;
        page.Rows.First(row => row.Role == "Security Administrator").IsTicked = true;
        page.ActOnTickedCommand.Execute(null);
        PimRequestViewModel request = page.Request!;

        await request.ReadLimitsCommand.ExecutionTask!;

        Assert.AreEqual((240d, 240d, string.Empty), (request.MostMinutes, request.Minutes, request.Duration));
        Assert.AreEqual("Each role's longest, 4h at least", request.DurationShown);
        request.Reason = "Incident 42";
        await request.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual("Global Reader: Activate for 8h (maximum) | Security Administrator: Activate for 4h (maximum)", string.Join(" | ", request.Lines.Select(line => $"{line.Name}: {line.What}")));
    }

    [TestMethod]
    public async Task A_duration_asked_before_the_settings_are_read_stays_asked_and_places_the_slider()
    {
        using PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Unread(page, "Global Reader");
        request.Duration = "90m";

        await request.ReadLimitsCommand.ExecuteAsync(null);

        Assert.AreEqual((90d, "90m", "1h 30m"), (request.Minutes, request.Duration, request.DurationShown));
    }

    [TestMethod]
    public async Task Settings_that_cannot_be_read_leave_the_duration_typed_and_the_tickets_fields_shown()
    {
        using PimPageViewModel page = await PageAsync();
        transport.Refusing = true;
        PimRequestViewModel request = Open(page, "Global Reader");

        await request.ReadLimitsCommand.ExecutionTask!;

        Assert.AreEqual((false, true, true, string.Empty), (request.HasSlider, request.TypesDuration, request.NeedsTicket, request.DurationShown));
        Assert.IsFalse(request.CanSlide);
    }

    [TestMethod]
    public async Task A_deactivation_reads_no_settings_and_has_no_slider()
    {
        using PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Security Reader");

        await request.ReadLimitsCommand.ExecuteAsync(null);

        Assert.AreEqual((false, false, false, false), (request.HasSlider, request.TypesDuration, request.IsReadingLimits, request.NeedsTicket));
    }

    [TestMethod]
    public async Task Each_field_shows_its_own_problem()
    {
        using PimPageViewModel page = await PageAsync();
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
        using PimPageViewModel page = await PageAsync();
        PimRequestViewModel request = Open(page, "Global Reader");

        request.Stage = RequestStage.Reading;
        string reading = request.BusyText;
        request.Stage = RequestStage.Sending;

        Assert.AreEqual(("Checking roles...", "Sending...", true), (reading, request.BusyText, request.IsBusy));
        Assert.IsFalse(request.CanEdit);
    }

    [TestMethod]
    public async Task Ticked_roles_go_in_one_plan_and_one_that_cannot_be_planned_is_left_out_so_the_rest_are_sent()
    {
        using PimPageViewModel page = await PageAsync();
        string[] roles = ["Security Administrator", "Contributor", "Global Reader"];
        foreach (string role in roles)
        {
            page.Rows.First(row => row.Role == role).IsTicked = true;
        }

        Assert.AreEqual(("3 selected", "Activate 3 roles..."), (page.SelectionText, page.TickedActionText));
        page.ActOnTickedCommand.Execute(null);
        PimRequestViewModel request = page.Request!;
        Assert.IsFalse(page.ActOnTickedCommand.CanExecute(null));

        // In the order listed: Azure before Entra, and by name within each.
        Assert.AreEqual(("Activate 3 roles", "Contributor, Global Reader, Security Administrator"), (request.Title, request.Where));
        request.Reason = "Incident 42";
        await request.ReviewCommand.ExecuteAsync(null);

        PlanLineViewModel contributor = request.Lines.Single(line => line.Name == "Contributor");
        Assert.AreEqual("Contributor Global Reader Security Administrator", string.Join(' ', request.Lines.Select(line => line.Name)));
        Assert.AreEqual(("1 role can't be changed. Leave it out to send the rest.", "Activate 2 roles", false), (request.Blocked, request.SendText, request.SendCommand.CanExecute(null)));

        request.LeaveOutCommand.Execute(contributor);
        Assert.AreEqual(("Left out", LineTone.Quiet, true), (contributor.What, contributor.Tone, contributor.IsLeftOut));
        Assert.IsEmpty(contributor.Notes);
        Assert.AreEqual((string.Empty, true), (request.Blocked, request.SendCommand.CanExecute(null)));

        // Put back, it blocks the plan again, with its problem; left out once more, the rest can go.
        request.PutBackCommand.Execute(contributor);
        Assert.AreEqual(("Contributor requires ticket information.", LineTone.Problem, false), (contributor.What, contributor.Tone, request.SendCommand.CanExecute(null)));
        Assert.Contains("Enter the ticket number.", contributor.Notes);
        request.LeaveOutCommand.Execute(contributor);

        await request.SendCommand.ExecuteAsync(null);

        Assert.AreEqual("Contributor: Left out | Global Reader: Succeeded | Security Administrator: Pending approval", string.Join(" | ", request.Lines.Select(line => $"{line.Name}: {line.What}")));
        Assert.IsFalse(request.LeaveOutCommand.CanExecute(contributor));
        Assert.IsTrue(request.Lines.All(line => !line.CanLeaveOut));

        // What was sent is unticked; what was left out stays ticked for the next go, though the roles were read again.
        Assert.AreEqual("Contributor", page.Rows.Single(row => row.IsTicked).Role);
        Assert.AreEqual(1, page.TickedCount);
        page.CloseRequestCommand.Execute(null);
        Assert.IsTrue(page.ActOnTickedCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task Ticked_roles_on_the_active_tab_are_deactivated_and_one_assigned_outright_is_left_alone()
    {
        using PimPageViewModel page = await PageAsync();
        page.Tab = PimTab.Active;
        page.Rows.First(row => row.Role == "Security Reader").IsTicked = true;
        page.Rows.First(row => row.State == PimRowState.Assigned).IsTicked = true;

        Assert.AreEqual("Deactivate 2 roles...", page.TickedActionText);
        page.ActOnTickedCommand.Execute(null);
        PimRequestViewModel request = page.Request!;
        await request.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(("Deactivate 2 roles", false, "Deactivate 1 role", string.Empty), (request.Title, request.IsActivation, request.SendText, request.Blocked));
        PlanLineViewModel assigned = request.Lines.Single(line => line.Name != "Security Reader");
        Assert.AreEqual(("Assigned (not activated), skipped", false), (assigned.What, assigned.CanLeaveOut));

        // Leaving out the one that would change leaves nothing to send.
        request.LeaveOutCommand.Execute(request.Lines.Single(line => line.Name == "Security Reader"));
        Assert.AreEqual(("No changes to send.", "Send", false), (request.Blocked, request.SendText, request.SendCommand.CanExecute(null)));
        Assert.IsFalse(request.LeaveOutCommand.CanExecute(assigned));
    }

    // An activation PIM took and is still provisioning is left alone: a second would be one more.
    [TestMethod]
    public async Task A_role_whose_activation_is_still_in_progress_is_skipped()
    {
        using DemoNetwork slow = new(clock, strict: true, provisioning: TimeSpan.FromMinutes(2));
        using ProfileSessions slowSessions = new(DemoTenant.Parts(clock, slow));
        using PimPageViewModel page = new(slowSessions.For(DemoTenant.Profile), clock);
        await page.RefreshCommand.ExecuteAsync(null);
        PimRequestViewModel first = Open(page, "Global Reader");
        (first.Reason, first.Duration) = ("Incident 42", "1h");
        await first.ReviewCommand.ExecuteAsync(null);
        await first.SendCommand.ExecuteAsync(null);

        PimRequestViewModel again = Open(page, "Global Reader");
        again.Reason = "Incident 42";
        await again.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual("Global Reader: Activation in progress, skipped", Line(again));
        Assert.AreEqual(1, slow.Asked.Count(asked => asked.StartsWith("POST ", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void A_request_is_for_one_role_or_more() =>
        Assert.ThrowsExactly<ArgumentException>(() => new PimRequestViewModel([], PimAction.Activate, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask, new Dictionary<RoleKey, PimSettings>()));

    [TestMethod]
    public async Task More_than_three_roles_are_named_three_then_counted()
    {
        using PimPageViewModel page = await PageAsync();
        PimRoleRowViewModel[] rows = [.. page.Rows.Take(5)];

        PimRequestViewModel request = new(rows, PimAction.Activate, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask, new Dictionary<RoleKey, PimSettings>());

        Assert.AreEqual($"{rows[0].Role}, {rows[1].Role}, {rows[2].Role} and 2 more", request.Where);
        Assert.AreEqual(5, request.WhereDetail.Split(Environment.NewLine).Length);
    }

    private async Task<PimPageViewModel> PageAsync()
    {
        PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        await page.RefreshCommand.ExecuteAsync(null);
        return page;
    }

    // A request for a role whose settings are not read yet: the page starts that read as it opens one.
    private PimRequestViewModel Unread(PimPageViewModel page, string role) =>
        new(page.Rows.First(row => row.Role == role), sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask, new Dictionary<RoleKey, PimSettings>());

    private static PimRequestViewModel Open(PimPageViewModel page, string role)
    {
        page.ActCommand.Execute(page.Rows.First(row => row.Role == role));
        return page.Request!;
    }

    private static string Line(PimRequestViewModel request) => $"{request.Lines.Single().Name}: {request.Lines.Single().What}";
}
