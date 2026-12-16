using LibreDevOps.Ldo.Atlassian.Profiles;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;

namespace LibreDevOps.Ldo.Atlassian.Tests.Profiles;

[TestClass]
public sealed class AtlassianSettingsTests
{
    [TestMethod]
    public void Profiles_are_read_with_the_clis_keys_and_the_default_opens()
    {
        AtlassianSettings settings = Read("""
            {
              "default_profile": "work",
              "profiles": {
                "home": { "site": "fabrikam", "email": "me@fabrikam.example" },
                "work": { "site": "https://contoso.atlassian.net/", "email": " a.fraser@contoso.example ", "description": "Work", "token_env": "JIRA_TOKEN" }
              }
            }
            """);

        AtlassianProfile work = settings.Default!;
        Assert.AreEqual(("work", new Uri("https://contoso.atlassian.net"), "a.fraser@contoso.example", "Work"), (work.Name, work.Site, work.Email, work.Description));
        Assert.AreEqual(new Uri("https://fabrikam.atlassian.net"), settings.Profiles[0].Site);
        Assert.AreEqual("ldo-dotnet/atlassian/work", work.SecretName);
    }

    [TestMethod]
    public void Without_a_default_the_first_opens_and_without_the_section_none_does()
    {
        Assert.AreEqual("b", Read("""{"profiles":{"b":{"site":"b","email":"b@b.example"},"a":{"site":"a","email":"a@a.example"}}}""").Default?.Name);
        Assert.IsNull(Read("{}").Default);
        Assert.AreSame(AtlassianSettings.Empty, AtlassianSettings.From(SettingsFile.Parse("{}", "s")));
    }

    [TestMethod]
    [DataRow("contoso", "https://contoso.atlassian.net/")]
    [DataRow(" https://jira.contoso.example ", "https://jira.contoso.example/")]
    [DataRow("https://jira.contoso.example:8443", "https://jira.contoso.example:8443/")]
    [DataRow("http://contoso.atlassian.net", null)]
    [DataRow("https://contoso.atlassian.net/jira", null)]
    [DataRow("https://contoso.atlassian.net/?a=b", null)]
    [DataRow("https://me@contoso.atlassian.net", null)]
    [DataRow("Contoso Ltd", null)]
    public void A_site_is_a_bare_name_or_an_https_address_with_no_path(string written, string? site) =>
        Assert.AreEqual(site, AtlassianSettings.SiteOf(written)?.AbsoluteUri);

    [TestMethod]
    [DataRow("""{"profile":{}}""", "settings.unknown.key")]
    [DataRow("""{"profiles":{"w":{"site":"contoso","email":"a@contoso.example","token":"x"}}}""", "settings.unknown.key")]
    [DataRow("""{"profiles":{"-w":{"site":"contoso","email":"a@contoso.example"}}}""", "settings.atlassian.bad.name")]
    [DataRow("""{"profiles":{"w\n":{"site":"contoso","email":"a@contoso.example"}}}""", "settings.atlassian.bad.name")]
    [DataRow("""{"profiles":{"w":{"email":"a@contoso.example"}}}""", "settings.missing")]
    [DataRow("""{"profiles":{"w":{"site":"contoso"}}}""", "settings.missing")]
    [DataRow("""{"profiles":{"w":{"site":"http://contoso.example","email":"a@contoso.example"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"w":{"site":"contoso","email":"a.fraser"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"w":{"site":"contoso","email":"a:b@contoso.example"}}}""", "settings.bad.field")]
    [DataRow("""{"default_profile":"q","profiles":{"w":{"site":"contoso","email":"a@contoso.example"}}}""", "settings.atlassian.no.default")]
    public void What_cannot_be_used_is_refused_and_says_why(string json, string code)
    {
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => Read(json));

        Assert.AreEqual(code, refused.Code);
        Assert.IsNotNull(refused.Hint);
    }

    private static AtlassianSettings Read(string section) =>
        AtlassianSettings.From(SettingsFile.Parse($"{{\"atlassian\":{section}}}", "settings.json"));
}
