using System.Text.Json;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;

namespace LibreDevOps.Ldo.Core.Tests.Apis;

[TestClass]
public sealed class ApiSettingsTests
{
    [TestMethod]
    public void The_apis_are_read_in_the_files_order_each_with_its_address_ending_in_a_slash()
    {
        IReadOnlyList<HttpApi> apis = ApiSettings.From(SettingsFile.Parse("""
            {"apis": {
              "cmdb": {"name": "CMDB", "base_url": "https://cmdb.contoso.example/api", "auth": "basic", "user": "svc-ldo"},
              "status": {"base_url": " https://status.contoso.example ", "auth": "none"},
              "tickets": {"name": "Tickets", "base_url": "https://tickets.contoso.example:8443/v2/", "auth": "bearer"}
            }}
            """, "settings.json"));

        Assert.HasCount(3, apis);
        Assert.AreEqual(new HttpApi("cmdb", "CMDB", new Uri("https://cmdb.contoso.example/api/"), ApiAuth.Basic, "svc-ldo"), apis[0]);
        Assert.AreEqual(new HttpApi("status", "status", new Uri("https://status.contoso.example/"), ApiAuth.None, null), apis[1]);
        Assert.AreEqual(new HttpApi("tickets", "Tickets", new Uri("https://tickets.contoso.example:8443/v2/"), ApiAuth.Bearer, null), apis[2]);
        Assert.AreEqual("ldo-dotnet/api/cmdb", apis[0].SecretName);
        Assert.AreEqual((true, false, true), (apis[0].TakesSecret, apis[1].TakesSecret, apis[2].TakesSecret));
        Assert.AreEqual(("basic, as svc-ldo", "none", "bearer token"), (apis[0].AuthWords, apis[1].AuthWords, apis[2].AuthWords));
    }

    [TestMethod]
    public void A_file_with_no_apis_table_names_none() =>
        Assert.IsEmpty(ApiSettings.From(SettingsFile.Parse("""{"microsoft": {}}""", "settings.json")));

    [TestMethod]
    [DataRow("http://cmdb.contoso.example/api/")]
    [DataRow("https://svc-ldo:hunter2@cmdb.contoso.example/api/")]
    [DataRow("https://svc-ldo@cmdb.contoso.example/api/")]
    [DataRow("https://cmdb.contoso.example/api/?limit=10")]
    [DataRow("https://cmdb.contoso.example/api/?")]
    [DataRow("https://cmdb.contoso.example/api/#top")]
    [DataRow("https://cmdb.contoso.example/api/../admin/")]
    [DataRow("https://cmdb.contoso.example/api/./")]
    [DataRow("https://cmdb.contoso.example/api/%2e%2e/admin/")]
    [DataRow("https://cmdb.contoso.example\\@evil.example/")]
    [DataRow("cmdb.contoso.example/api/")]
    [DataRow("/api/")]
    [DataRow("ftp://cmdb.contoso.example/")]
    [DataRow("https:///api/")]
    [DataRow("")]
    public void A_base_url_that_is_not_a_plain_https_address_is_refused_naming_its_key(string written)
    {
        ConfigException error = Refused("""{"apis": {"cmdb": {"auth": "none", "base_url": """ + "\"" + JsonEncodedText.Encode(written) + "\"}}}");

        Assert.AreEqual("settings.bad.field", error.Code, written);
        Assert.AreEqual("apis.cmdb.base_url", Key(error));
    }

    [TestMethod]
    public void A_base_url_with_a_control_character_inside_is_refused_and_spaces_at_its_ends_are_left_out()
    {
        Assert.IsNull(ApiSettings.BaseUrlOf("https://cmdb.contoso.example/a\npi/"));
        Assert.IsNull(ApiSettings.BaseUrlOf("https://cmdb.contoso.example/a\tpi/"));
        Assert.AreEqual(new Uri("https://cmdb.contoso.example/api/"), ApiSettings.BaseUrlOf(" https://cmdb.contoso.example/api\n"));
    }

    [TestMethod]
    [DataRow("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "none", "headers": {}}}}""", "settings.unknown.key")]
    [DataRow("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "none", "api_key": "abc"}}}""", "settings.unknown.key")]
    [DataRow("""{"apis": {"cm db": {"base_url": "https://cmdb.contoso.example/", "auth": "none"}}}""", "apis.bad.id")]
    [DataRow("""{"apis": {"-cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "none"}}}""", "apis.bad.id")]
    [DataRow("""{"apis": {"cmdb/x": {"base_url": "https://cmdb.contoso.example/", "auth": "none"}}}""", "apis.bad.id")]
    [DataRow("""{"apis": {"cmdb": {"auth": "none"}}}""", "settings.missing")]
    [DataRow("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/"}}}""", "settings.missing")]
    [DataRow("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "ntlm"}}}""", "settings.bad.field")]
    [DataRow("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "Basic", "user": "svc-ldo"}}}""", "settings.bad.field")]
    [DataRow("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "basic"}}}""", "settings.bad.field")]
    [DataRow("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "basic", "user": "svc:ldo"}}}""", "settings.bad.field")]
    [DataRow("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "bearer", "user": "svc-ldo"}}}""", "settings.bad.field")]
    [DataRow("""{"apis": {"cmdb": {"name": "", "base_url": "https://cmdb.contoso.example/", "auth": "none"}}}""", "settings.bad.field")]
    [DataRow("""{"apis": {"cmdb": {"name": 7, "base_url": "https://cmdb.contoso.example/", "auth": "none"}}}""", "settings.bad.field")]
    [DataRow("""{"apis": {"cmdb": "https://cmdb.contoso.example/"}}""", "settings.not.table")]
    [DataRow("""{"apis": []}""", "settings.not.table")]
    public void A_table_that_can_not_be_used_is_refused_saying_why(string json, string code) => Assert.AreEqual(code, Refused(json).Code);

    [TestMethod]
    public void A_name_that_is_too_long_is_refused() =>
        Assert.AreEqual("settings.bad.field", Refused("""{"apis": {"cmdb": {"base_url": "https://cmdb.contoso.example/", "auth": "none", "name": """ + "\"" + new string('C', ApiSettings.LongestName + 1) + "\"}}}").Code);

    private static ConfigException Refused(string json) =>
        Assert.ThrowsExactly<ConfigException>(() => ApiSettings.From(SettingsFile.Parse(json, "settings.json")));

    private static string? Key(LdoException error) => error.What.Values.FirstOrDefault(value => value.Name == "key").Value?.ToString();
}
