using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Welcome;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Tests.Welcome;

[TestClass]
public sealed class StarterSettingsTests
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";

    [TestMethod]
    public void An_azure_cli_profile_is_written_as_the_cli_lays_it_out_and_reads_back()
    {
        string text = StarterSettings.Text(new(" main ", $" {Tenant} ", Browser: false, "ignored", "Contoso production", string.Empty, string.Empty));

        Assert.AreEqual(
            $$"""
            {
              "microsoft": {
                "default_profile": "main",
                "profiles": {
                  "main": {
                    "tenant_id": "{{Tenant}}",
                    "auth": "azure-cli",
                    "description": "Contoso production"
                  }
                }
              }
            }
            """.ReplaceLineEndings() + Environment.NewLine,
            text.ReplaceLineEndings());
        AppSettings read = AppSettings.From(SettingsFile.Parse(text, "settings.json"));
        Assert.AreEqual(("main", Tenant, SignInMethod.AzureCli), (read.Microsoft.Default?.Name, read.Microsoft.Default?.TenantId, read.Microsoft.Default?.Auth));
        Assert.IsNull(read.Atlassian.Default);
    }

    [TestMethod]
    public void A_browser_profile_keeps_its_client_and_a_jira_site_goes_under_the_same_name()
    {
        string text = StarterSettings.Text(new("soc", Tenant, Browser: true, Tenant, string.Empty, "contoso", "a.fraser@contoso.example"));

        AppSettings read = AppSettings.From(SettingsFile.Parse(text, "settings.json"));

        Assert.AreEqual((SignInMethod.Interactive, Tenant), (read.Microsoft.Default?.Auth, read.Microsoft.Default?.ClientId));
        Assert.AreEqual(("soc", "https://contoso.atlassian.net/", "a.fraser@contoso.example"), (read.Atlassian.Default?.Name, read.Atlassian.Default?.Site.ToString(), read.Atlassian.Default?.Email));
        Assert.DoesNotContain("description", text);
    }

    [TestMethod]
    public void An_email_with_no_site_still_writes_the_jira_part_so_the_reader_can_say_what_is_missing()
    {
        string text = StarterSettings.Text(new("main", Tenant, Browser: false, string.Empty, string.Empty, " ", "a@b.example"));

        Assert.IsNotNull(AppSettings.From(SettingsFile.Parse(text, "settings.json")).AtlassianProblem);
    }
}
