using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class AppSettingsTests
{
    [TestMethod]
    public void Each_vendor_reads_its_own_section_and_the_clis_other_vendor_is_let_be()
    {
        string file = Path.Join(Path.GetTempPath(), $"ldo-app-settings-{Guid.NewGuid():N}.json");
        File.WriteAllText(file, """
            {
              "microsoft": { "profiles": { "contoso": { "tenant_id": "aaaaaaaa-0000-0000-0000-000000000001" } } },
              "atlassian": { "profiles": { "work": { "site": "contoso", "email": "a.fraser@contoso.example" } } },
              "servicenow": {}
            }
            """);
        try
        {
            AppSettings settings = AppSettings.Load(file);
            Assert.AreEqual("contoso", settings.Microsoft.Default?.Name);
            Assert.AreEqual(new Uri("https://contoso.atlassian.net"), settings.Atlassian.Default?.Site);
            Assert.IsNull(settings.AtlassianProblem);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void A_broken_atlassian_table_stays_with_atlassian_and_the_microsoft_profiles_still_open()
    {
        AppSettings settings = AppSettings.From(Core.Settings.SettingsFile.Parse("""
            {
              "microsoft": { "profiles": { "contoso": { "tenant_id": "aaaaaaaa-0000-0000-0000-000000000001" } } },
              "atlassian": { "profiles": { "work": { "site": "http://contoso.example", "email": "a.fraser@contoso.example" } } }
            }
            """, "s"));

        Assert.AreEqual("contoso", settings.Microsoft.Default?.Name);
        Assert.IsNull(settings.Atlassian.Default);
        Assert.Contains("atlassian.profiles.work.site", settings.AtlassianProblem?.Text ?? string.Empty);
    }

    [TestMethod]
    public void A_broken_microsoft_table_stops_the_file()
    {
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => AppSettings.From(Core.Settings.SettingsFile.Parse("""{"microsoft":{"profiles":{"p":{}}}}""", "s")));

        Assert.AreEqual("settings.missing", refused.Code);
    }

    [TestMethod]
    public void A_file_that_is_not_there_holds_no_profiles() =>
        Assert.IsNull(AppSettings.Load(Path.Join(Path.GetTempPath(), $"ldo-none-{Guid.NewGuid():N}.json")).Microsoft.Default);

    [TestMethod]
    public void A_section_the_app_does_not_know_is_refused()
    {
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => AppSettings.From(Core.Settings.SettingsFile.Parse("""{"profiles":{}}""", "s")));

        Assert.AreEqual("settings.unknown.key", refused.Code);
    }

    [TestMethod]
    public void Runbooks_are_read_and_a_broken_runbooks_table_stays_with_them_and_the_profiles_still_open()
    {
        string microsoft = /*lang=json,strict*/ """{"profiles":{"contoso":{"tenant_id":"aaaaaaaa-0000-0000-0000-000000000001"}}}""";
        AppSettings good = AppSettings.From(Core.Settings.SettingsFile.Parse("{\"microsoft\":" + microsoft + ",\"runbooks\":" + Runs.RunbookSettingsTests.DailyChecks + "}", "settings.json"));
        AppSettings broken = AppSettings.From(Core.Settings.SettingsFile.Parse("""
            {"microsoft":{"profiles":{"contoso":{"tenant_id":"aaaaaaaa-0000-0000-0000-000000000001"}}},"atlassian":{"profiles":{"w":{"site":"x"}}},"runbooks":{"d":{}}}
            """, "settings.json"));

        Assert.AreEqual(("windows-11-daily-checks", null), (good.Runbooks.Single().Id, good.RunbooksProblem));
        Assert.AreEqual(("contoso", 0, "settings.missing"), (broken.Microsoft.Default?.Name, broken.Runbooks.Count, broken.RunbooksProblem?.Code));
        Assert.IsNotNull(broken.AtlassianProblem);
    }
}
