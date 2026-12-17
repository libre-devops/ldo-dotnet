using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Jira;

[TestClass]
public sealed class JiraPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;

    public JiraPageViewModelTests() => network = new DemoNetwork(clock, strict: true);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void With_no_profile_it_says_how_to_add_one_and_any_problem_with_the_file()
    {
        Problem problem = Problem.From(new ConfigException(new Phrase(new TextEntry("t.what", "It is wrong."), []), new Phrase(new TextEntry("t.hint", "Fix it."), [])));

        JiraPageViewModel page = new(null, problem, clock);

        Assert.AreEqual(("jira", false, true), (page.Id, page.HasProfile, page.HasNoProfile));
        Assert.AreEqual((SignInTone.Quiet, AppTexts.JiraStateNoProfile.Format()), (page.Tone, page.Text));
        Assert.AreEqual((true, "It is wrong.", "Fix it."), (page.HasSettingsProblem, page.SettingsProblemText, page.SettingsProblemHint));
        page.CheckCommand.Execute(null);
        page.UseTokenCommand.Execute("x");
        page.ForgetCommand.Execute(null);
        Assert.AreEqual(SignInTone.Quiet, page.Tone);
    }

    [TestMethod]
    public async Task A_profile_shows_its_site_and_account_and_who_the_token_reads_as_once_checked()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));

        Assert.AreEqual((DemoJiraSite.Host, DemoJiraSite.Email, "ldo-dotnet/atlassian/contoso-demo"), (page.Site, page.Email, page.SecretName));
        Assert.Contains("ldo-dotnet/atlassian/contoso-demo", page.TokenWhereText);
        Assert.AreEqual(AtlassianState.NotChecked, page.State);

        await page.CheckCommand.ExecuteAsync(null);

        Assert.AreEqual((AtlassianState.SignedIn, SignInTone.Good, "Avery Quinn"), (page.State, page.Tone, page.Text));
        Assert.AreEqual($"Signed in to {DemoJiraSite.Host} as Avery Quinn.", page.Detail);
        Assert.IsTrue(page.HasToken);
    }

    [TestMethod]
    public async Task An_issue_is_looked_up_once_signed_in_and_a_missing_one_says_why()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        page.IssueKey = DemoJiraSite.ChecksIssue;
        Assert.IsFalse(page.LookUpCommand.CanExecute(null));
        await page.CheckCommand.ExecuteAsync(null);

        await page.LookUpCommand.ExecuteAsync(null);

        Assert.AreEqual((true, "In Progress", "2026-12-16 06:00", false), (page.HasIssue, page.Issue?.Status, page.UpdatedText, page.HasLookUpProblem));
        page.IssueKey = "SOC-9";
        await page.LookUpCommand.ExecuteAsync(null);
        Assert.AreEqual((false, true), (page.HasIssue, page.HasLookUpProblem));
        Assert.Contains("Issue does not exist", page.LookUpText);
        page.IssueKey = "not a key";
        await page.LookUpCommand.ExecuteAsync(null);
        Assert.AreEqual("not a key is not an issue key.", page.LookUpText);
        Assert.IsNotEmpty(page.LookUpHint);
    }

    [TestMethod]
    public async Task A_token_is_given_checked_and_forgotten_and_the_page_follows()
    {
        MemorySecretStore secrets = new();
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network) with { Secrets = secrets });
        await page.CheckCommand.ExecuteAsync(null);
        Assert.AreEqual((AtlassianState.NoToken, SignInTone.Attention, false), (page.State, page.Tone, page.ForgetCommand.CanExecute(null)));

        await page.UseTokenCommand.ExecuteAsync("   ");
        Assert.AreEqual(AtlassianState.NoToken, page.State);
        await page.UseTokenCommand.ExecuteAsync(DemoJiraSite.Token);
        Assert.AreEqual(AtlassianState.SignedIn, page.State);
        Assert.IsTrue(page.ForgetCommand.CanExecute(null));

        page.ForgetCommand.Execute(null);

        Assert.AreEqual((AtlassianState.NoToken, false, false), (page.State, page.HasToken, page.LookUpCommand.CanExecute(null)));
        Assert.IsNull(secrets.Read(DemoTenant.JiraProfile.SecretName));
    }

    [TestMethod]
    public async Task A_refused_token_asks_for_another_and_says_why()
    {
        MemorySecretStore secrets = new();
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network) with { Secrets = secrets });

        await page.UseTokenCommand.ExecuteAsync("a-guess");

        Assert.AreEqual((AtlassianState.Refused, SignInTone.Attention, AppTexts.JiraStateRefused.Format()), (page.State, page.Tone, page.Text));
        Assert.Contains("did not take the email and API token", page.Detail);
    }

    [TestMethod]
    public async Task A_search_lists_what_it_found_and_says_how_many()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        Assert.AreEqual(("statusCategory != Done ORDER BY updated DESC", false, false), (page.JqlText, page.SearchCommand.CanExecute(null), page.ReadProjectsCommand.CanExecute(null)));
        await page.CheckCommand.ExecuteAsync(null);

        await page.SearchCommand.ExecuteAsync(null);

        Assert.AreEqual((true, "7 issues found.", false, false), (page.HasResults, page.SearchText, page.HasSearchProblem, page.IsSearching));
        JiraIssueRowViewModel first = page.Results[0];
        Assert.AreEqual(("SOC-1051", "Phishing campaign against finance: contain and report", "In Progress", "DOING"), (first.Key, first.Summary, first.StatusText, first.StatusKey));
        Assert.AreEqual(("Incident · Sam Patel · Highest", "2026-12-16 08:00"), (first.CaptionText, first.UpdatedText));
        Assert.AreEqual("Task · Unassigned · High", page.Results.Single(row => row.Key == "SOC-1050").CaptionText);
        Assert.AreEqual("TODO", page.Results.Single(row => row.Key == "SOC-1050").StatusKey);
    }

    [TestMethod]
    public async Task A_search_reads_at_most_the_number_chosen_and_says_there_are_more()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        Assert.AreEqual("First 50|First 200|First 1000", string.Join('|', page.Mosts.Select(most => most.Text)));

        page.ChooseMostCommand.Execute(page.Mosts[2]);
        Assert.AreEqual("False True", $"{page.Mosts[0].IsChosen} {page.Mosts[2].IsChosen}");
        page.ChooseMostCommand.Execute(null);
        Assert.IsTrue(page.Mosts[0].IsChosen);
        page.JqlText = "project = SOC ORDER BY updated DESC";
        await page.SearchCommand.ExecuteAsync(null);

        Assert.AreEqual("7 issues found.", page.SearchText);
        page.JqlText = "labels = finance";
        await page.SearchCommand.ExecuteAsync(null);
        Assert.AreEqual("1 issue found.", page.SearchText);
        page.JqlText = "labels = nothing-has-this";
        await page.SearchCommand.ExecuteAsync(null);
        Assert.AreEqual((false, "No issues match the query."), (page.HasResults, page.SearchText));
    }

    [TestMethod]
    public void A_search_that_finds_more_than_it_reads_says_so()
    {
        JiraIssue issue = new("OPS-1", "s", "To Do", false, null, null);

        Assert.AreEqual("The first 2 issues found: there are more. Narrow the query, or read more.", JiraPageViewModel.Said(new JiraSearch([issue, issue], More: true)));
        Assert.AreEqual("2 issues found.", JiraPageViewModel.Said(new JiraSearch([issue, issue], More: false)));
        Assert.AreEqual("No issues match the query.", JiraPageViewModel.Said(new JiraSearch([], More: true)));
        Assert.ThrowsExactly<ArgumentNullException>(() => JiraPageViewModel.Said(null!));
    }

    [TestMethod]
    public async Task A_query_jira_will_not_read_says_why_and_keeps_what_was_found_before()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        await page.SearchCommand.ExecuteAsync(null);

        page.JqlText = "colour = red";
        await page.SearchCommand.ExecuteAsync(null);

        Assert.AreEqual((true, 7), (page.HasSearchProblem, page.Results.Count));
        Assert.Contains("Field 'colour' does not exist", page.SearchProblemText);
        page.JqlText = "project = OPS\nAND x";
        await page.SearchCommand.ExecuteAsync(null);
        Assert.AreEqual("A JQL query is text: it cannot hold control characters.", page.SearchProblemText);
        Assert.IsNotEmpty(page.SearchProblemHint);
        page.JqlText = "labels = finance";
        await page.SearchCommand.ExecuteAsync(null);
        Assert.AreEqual((false, string.Empty), (page.HasSearchProblem, page.SearchProblemHint));
    }

    [TestMethod]
    public async Task The_projects_are_read_and_one_chosen_searches_its_issues_not_done()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        Assert.IsFalse(page.HasProjects);

        await page.ReadProjectsCommand.ExecuteAsync(null);
        Assert.AreEqual((true, "OPS SOC"), (page.HasProjects, string.Join(' ', page.Projects.Select(project => project.Key))));
        await page.ChooseProjectCommand.ExecuteAsync(page.Projects[0]);

        Assert.AreEqual("project = OPS AND statusCategory != Done ORDER BY updated DESC", page.JqlText);
        Assert.AreEqual("OPS-212 OPS-210", string.Join(' ', page.Results.Select(row => row.Key)));
        await page.ChooseProjectCommand.ExecuteAsync(null);
        Assert.AreEqual(2, page.Results.Count);
        await page.ReadProjectsCommand.ExecuteAsync(null);
        Assert.HasCount(2, page.Projects);
    }

    [TestMethod]
    public async Task An_issue_chosen_from_a_search_is_shown_with_all_that_is_known_of_it()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        page.IssueKey = "SOC-9";
        await page.LookUpCommand.ExecuteAsync(null);
        await page.SearchCommand.ExecuteAsync(null);
        Assert.IsEmpty(page.IssueFacts);

        page.ChooseIssueCommand.Execute(page.Results[0]);

        Assert.AreEqual(("SOC-1051", "SOC-1051", false), (page.Issue?.Key, page.IssueKey, page.HasLookUpProblem));
        Assert.AreEqual(
            "type: Incident|priority: Highest|project: SOC|reporter: Avery Quinn|labels: phishing, finance|created: 2026-12-14 09:00",
            string.Join('|', page.IssueFacts.Select(fact => $"{fact.Label}: {fact.Value}")));
        page.ChooseIssueCommand.Execute(null);
        Assert.AreEqual("SOC-1051", page.Issue?.Key);

        // In the zone chosen for times, as every page shows them.
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        await page.SearchCommand.ExecuteAsync(null);
        Assert.AreEqual(("created: 2026-12-14 11:00", "2026-12-16 10:00"), ($"{page.IssueFacts[^1].Label}: {page.IssueFacts[^1].Value}", page.Results[0].UpdatedText));
    }

    [TestMethod]
    public async Task An_issue_with_no_labels_leaves_that_fact_out()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        page.JqlText = "project = OPS AND assignee = EMPTY";
        await page.SearchCommand.ExecuteAsync(null);

        page.ChooseIssueCommand.Execute(page.Results.Single());

        Assert.AreEqual("type|priority|project|reporter|created", string.Join('|', page.IssueFacts.Select(fact => fact.Label)));
    }

    [TestMethod]
    public async Task Forgetting_the_token_clears_what_was_found()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network) with { Secrets = new MemorySecretStore() });
        await page.UseTokenCommand.ExecuteAsync(DemoJiraSite.Token);
        await page.SearchCommand.ExecuteAsync(null);
        Assert.IsTrue(page.HasResults);

        page.ForgetCommand.Execute(null);

        Assert.AreEqual((false, 0, string.Empty, false), (page.HasResults, page.Results.Count, page.SearchText, page.SearchCommand.CanExecute(null)));
    }

    [TestMethod]
    public void The_palette_offers_a_check_and_a_search_with_a_profile_and_nothing_without()
    {
        Assert.AreEqual("Check the Jira sign-in again|Search Jira issues", string.Join('|', Page(DemoTenant.JiraParts(clock, network)).PaletteActions.Select(item => item.Name)));
        Assert.IsEmpty(new JiraPageViewModel(null, null, clock).PaletteActions);
    }

    [TestMethod]
    public async Task Issues_ticked_are_counted_changed_together_and_read_again_once_sent()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        await page.SearchCommand.ExecuteAsync(null);
        Assert.IsFalse(page.ChangeTickedCommand.CanExecute(null));

        page.Results.Single(row => row.Key == "SOC-1050").IsTicked = true;
        page.Results.Single(row => row.Key == "OPS-210").IsTicked = true;
        Assert.AreEqual((2, true, "Change 2 ticked"), (page.TickedCount, page.HasTicked, page.ChangeTickedText));
        page.ChangeTickedCommand.Execute(null);
        JiraChangeViewModel change = page.Change!;
        Assert.AreEqual(("Change 2 issues", true, false), (change.Title, page.HasChange, page.ChangeTickedCommand.CanExecute(null)));
        change.StatusText = "In Progress";
        await change.ReviewCommand.ExecuteAsync(null);
        await change.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((0, "In Progress", "In Progress"), (page.TickedCount, page.Results.Single(row => row.Key == "SOC-1050").StatusText, page.Results.Single(row => row.Key == "OPS-210").StatusText));
        Assert.AreEqual("OPS-210 SOC-1050", $"{page.Results[0].Key} {page.Results[1].Key}", "Both changed now, so first, by key.");
        page.CloseChangeCommand.Execute(null);
        Assert.IsFalse(page.HasChange);
    }

    [TestMethod]
    public async Task Ticks_stay_on_the_issues_still_found_and_are_taken_off_all_at_once()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        await page.SearchCommand.ExecuteAsync(null);
        page.Results.Single(row => row.Key == "SOC-1050").IsTicked = true;
        page.Results.Single(row => row.Key == "OPS-210").IsTicked = true;

        page.JqlText = "project = SOC";
        await page.SearchCommand.ExecuteAsync(null);
        Assert.AreEqual(1, page.TickedCount);
        page.UntickAllCommand.Execute(null);

        Assert.AreEqual((0, false), (page.TickedCount, page.UntickAllCommand.CanExecute(null)));
    }

    [TestMethod]
    public async Task The_issue_shown_is_changed_on_its_own_and_read_again_once_sent()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        Assert.IsFalse(page.ChangeIssueCommand.CanExecute(null));
        page.IssueKey = "OPS-210";
        await page.LookUpCommand.ExecuteAsync(null);

        page.ChangeIssueCommand.Execute(null);
        JiraChangeViewModel change = page.Change!;
        Assert.AreEqual("Change OPS-210: Laptop for the new starter in HR", change.Title);
        change.ChooseCommand.Execute(change.Assignees[1]);
        await change.ReviewCommand.ExecuteAsync(null);
        await change.SendCommand.ExecuteAsync(null);

        Assert.AreEqual("Avery Quinn", page.Issue?.Assignee);
        Assert.IsFalse(page.HasResults, "No search was run, so none is run again.");
    }

    [TestMethod]
    public async Task The_issue_shown_from_a_search_is_changed_as_that_row()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        await page.SearchCommand.ExecuteAsync(null);
        page.ChooseIssueCommand.Execute(page.Results[0]);

        page.ChangeIssueCommand.Execute(null);

        Assert.AreSame(page.Results[0], page.Change!.Rows.Single());
    }

    [TestMethod]
    public async Task The_panel_stays_open_while_it_reads_and_one_shown_that_is_gone_says_so_after()
    {
        JiraPageViewModel page = Page(DemoTenant.JiraParts(clock, network));
        await page.CheckCommand.ExecuteAsync(null);
        page.IssueKey = "SOC-1050";
        await page.LookUpCommand.ExecuteAsync(null);
        page.ChangeIssueCommand.Execute(null);
        JiraChangeViewModel change = page.Change!;
        change.Comment = "Seen.";
        await change.ReviewCommand.ExecuteAsync(null);

        // The issue is looked up under another key that is not there, so reading it again fails.
        typeof(JiraPageViewModel).GetProperty(nameof(JiraPageViewModel.Issue))!.SetValue(page, page.Issue! with { Key = "SOC-9" });
        await change.SendCommand.ExecuteAsync(null);

        Assert.Contains("Issue does not exist", page.LookUpText);
    }

    [TestMethod]
    [DataRow(AtlassianState.NotChecked, SignInTone.Quiet)]
    [DataRow(AtlassianState.Checking, SignInTone.Busy)]
    [DataRow(AtlassianState.SignedIn, SignInTone.Good)]
    [DataRow(AtlassianState.NoToken, SignInTone.Attention)]
    [DataRow(AtlassianState.Refused, SignInTone.Attention)]
    [DataRow(AtlassianState.Failed, SignInTone.Bad)]
    [DataRow((AtlassianState)99, SignInTone.Quiet)]
    public void Each_state_has_its_tone(AtlassianState state, SignInTone tone) =>
        Assert.AreEqual(tone, JiraPageViewModel.Look(state).Tone);

    private JiraPageViewModel Page(AtlassianParts parts) => new(new AtlassianSession(DemoTenant.JiraProfile, parts), null, clock);
}
