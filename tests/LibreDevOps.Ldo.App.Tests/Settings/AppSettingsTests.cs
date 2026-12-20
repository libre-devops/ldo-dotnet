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

    // An apis table that can't be used is said in Settings, and its steps say their API isn't there:
    // the profiles and runbooks still open.
    [TestMethod]
    public void Apis_are_read_and_a_broken_apis_table_stays_with_them_and_the_profiles_still_open()
    {
        string microsoft = /*lang=json,strict*/ """{"profiles":{"contoso":{"tenant_id":"aaaaaaaa-0000-0000-0000-000000000001"}}}""";
        AppSettings good = AppSettings.From(Core.Settings.SettingsFile.Parse("{\"microsoft\":" + microsoft + ",\"apis\":{\"cmdb\":{\"name\":\"CMDB\",\"base_url\":\"https://cmdb.contoso.example/api/\",\"auth\":\"basic\",\"user\":\"svc-ldo\"}}}", "settings.json"));
        AppSettings broken = AppSettings.From(Core.Settings.SettingsFile.Parse("{\"microsoft\":" + microsoft + ",\"runbooks\":" + Runs.RunbookSettingsTests.DailyChecks + ",\"apis\":{\"cmdb\":{\"base_url\":\"https://svc:pw@cmdb.contoso.example/\",\"auth\":\"none\"}}}", "settings.json"));
        AppSettings none = AppSettings.From(Core.Settings.SettingsFile.Parse("{\"microsoft\":" + microsoft + "}", "settings.json"));

        Assert.AreEqual(("cmdb", "https://cmdb.contoso.example/api/", null), (good.Apis.Single().Id, good.Apis.Single().BaseUrl.AbsoluteUri, good.ApisProblem));
        Assert.AreEqual(("contoso", 0, 1, "settings.bad.field"), (broken.Microsoft.Default?.Name, broken.Apis.Count, broken.Runbooks.Count, broken.ApisProblem?.Code));
        Assert.DoesNotContain("pw@", broken.ApisProblem!.Text, "A password in a base URL is never said back.");
        Assert.AreEqual((0, null), (none.Apis.Count, none.ApisProblem));
    }

    [TestMethod]
    public void Hunts_are_read_and_a_broken_hunts_table_stays_with_them_and_the_runbooks_hunts_are_still_offered()
    {
        string microsoft = /*lang=json,strict*/ """{"profiles":{"contoso":{"tenant_id":"aaaaaaaa-0000-0000-0000-000000000001"}}}""";
        AppSettings good = AppSettings.From(Core.Settings.SettingsFile.Parse("{\"microsoft\":" + microsoft + ",\"hunts\":{\"alerts\":{\"name\":\"Alerts\",\"query\":\"AlertInfo\"}}}", "settings.json"));
        AppSettings broken = AppSettings.From(Core.Settings.SettingsFile.Parse("{\"microsoft\":" + microsoft + ",\"runbooks\":" + Runs.RunbookSettingsTests.DailyChecks + ",\"hunts\":{\"Bad\":{}}}", "settings.json"));

        Assert.AreEqual(("alerts", null), (good.Hunts.Single().Id, good.HuntsProblem));
        Assert.AreEqual(("contoso", 0, 1), (broken.Microsoft.Default?.Name, broken.Hunts.Count, broken.Runbooks.Count));
        Assert.AreEqual("settings.hunt.bad.id", broken.HuntsProblem?.Code);
        Assert.AreEqual(("updates", "settings.hunt.bad.id"), (broken.HuntLibrary.Entries.Single().Id, broken.HuntLibrary.Problem?.Code));
    }

    [TestMethod]
    public void The_telemetry_section_is_read_and_one_that_cannot_be_used_stops_the_file_being_used()
    {
        const string Microsoft = "\"microsoft\":{\"profiles\":{\"p\":{\"tenant_id\":\"aaaaaaaa-0000-0000-0000-000000000001\"}}}";

        AppSettings off = AppSettings.From(Core.Settings.SettingsFile.Parse("{" + Microsoft + "}", "s"));
        AppSettings on = AppSettings.From(Core.Settings.SettingsFile.Parse("{" + Microsoft + ",\"telemetry\":{\"otlp\":\"http://localhost:4318\"}}", "s"));
        AppSettings onWithBrokenJira = AppSettings.From(Core.Settings.SettingsFile.Parse("{" + Microsoft + ",\"atlassian\":[],\"telemetry\":{\"otlp\":\"http://localhost:4318\"}}", "s"));

        Assert.AreEqual((null, new Uri("http://localhost:4318"), new Uri("http://localhost:4318")), (off.Telemetry.Otlp, on.Telemetry.Otlp, onWithBrokenJira.Telemetry.Otlp));
        Assert.IsNotNull(onWithBrokenJira.AtlassianProblem);
        _ = Assert.ThrowsExactly<ConfigException>(() => AppSettings.From(Core.Settings.SettingsFile.Parse("{" + Microsoft + ",\"telemetry\":{\"otlp\":\"http://collector.example\"}}", "s")));
    }
}
