using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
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

        JiraPageViewModel page = new(null, problem);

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

        Assert.AreEqual((true, "In Progress", "2026-12-16 06:00 UTC", false), (page.HasIssue, page.Issue?.Status, page.UpdatedText, page.HasLookUpProblem));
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
    [DataRow(AtlassianState.NotChecked, SignInTone.Quiet)]
    [DataRow(AtlassianState.Checking, SignInTone.Busy)]
    [DataRow(AtlassianState.SignedIn, SignInTone.Good)]
    [DataRow(AtlassianState.NoToken, SignInTone.Attention)]
    [DataRow(AtlassianState.Refused, SignInTone.Attention)]
    [DataRow(AtlassianState.Failed, SignInTone.Bad)]
    [DataRow((AtlassianState)99, SignInTone.Quiet)]
    public void Each_state_has_its_tone(AtlassianState state, SignInTone tone) =>
        Assert.AreEqual(tone, JiraPageViewModel.Look(state).Tone);

    private static JiraPageViewModel Page(AtlassianParts parts) => new(new AtlassianSession(DemoTenant.JiraProfile, parts), null);
}
