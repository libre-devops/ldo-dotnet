using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class AppSettingsTests
{
    [TestMethod]
    public void The_microsoft_section_holds_the_profiles_and_the_clis_other_vendors_are_let_be()
    {
        string file = Path.Join(Path.GetTempPath(), $"ldo-app-settings-{Guid.NewGuid():N}.json");
        File.WriteAllText(file, """
            {
              "microsoft": { "profiles": { "contoso": { "tenant_id": "aaaaaaaa-0000-0000-0000-000000000001" } } },
              "atlassian": { "profiles": { "work": { "site": "https://contoso.atlassian.net" } } },
              "servicenow": {}
            }
            """);
        try
        {
            Assert.AreEqual("contoso", AppSettings.Load(file).Microsoft.Default?.Name);
        }
        finally
        {
            File.Delete(file);
        }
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
}
