using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;

namespace LibreDevOps.Ldo.Core.Tests.Settings;

[TestClass]
public sealed class SettingsTableTests
{
    private static readonly SettingsTable File = SettingsFile.Parse("""
        {
          "vendor": {
            "default": "prod",
            "profiles": {
              "dev": { "id": "AAAAAAAA-0000-0000-0000-000000000001", "site": "https://dev.example", "on": true, "kind": "b" },
              "prod": { "id": "seven", "n": 7, "site": "http://prod.example", "on": "yes", "kind": "z" }
            }
          },
          "flat": 1
        }
        """, "settings.json");

    private static SettingsTable Profiles => File.Table("vendor")!.Table("profiles")!;

    [TestMethod]
    public void A_tables_name_is_its_path_from_the_top_as_the_clis_config_names_it()
    {
        IReadOnlyList<SettingsTable> profiles = Profiles.Tables();

        Assert.AreEqual("vendor.profiles.dev vendor.profiles.prod", string.Join(' ', profiles.Select(table => table.Name)));
        Assert.AreEqual(("dev", "settings.json"), (profiles[0].Key, profiles[0].File));
    }

    [TestMethod]
    public void Values_are_read_in_their_shapes()
    {
        SettingsTable dev = Profiles.Tables()[0];

        Assert.AreEqual("aaaaaaaa-0000-0000-0000-000000000001", dev.Id("id"));
        Assert.AreEqual(new Uri("https://dev.example"), dev.Https("site"));
        Assert.IsTrue(dev.Flag("on"));
        Assert.AreEqual("b", dev.OneOf("kind", ["a", "b"]));
        Assert.AreEqual("prod", File.Table("vendor")!.Required("default"));
    }

    [TestMethod]
    public void A_key_that_is_not_there_reads_as_null()
    {
        SettingsTable dev = Profiles.Tables()[0];

        Assert.AreEqual((null, null, null, null, null, null), (dev.Text("x"), dev.Id("x"), dev.Https("x"), dev.Flag("x"), dev.OneOf("x", ["a"]), dev.Table("x")));
    }

    [TestMethod]
    [DataRow("id", "a GUID")]
    [DataRow("site", "an https address")]
    [DataRow("on", "true or false")]
    [DataRow("kind", "a, b or c")]
    public void A_value_of_the_wrong_shape_names_its_key_in_full(string key, string shape)
    {
        SettingsTable prod = Profiles.Tables()[1];

        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => Read(prod, key));

        Assert.AreEqual("settings.bad.field", refused.Code);
        Assert.AreEqual($"In the settings file, vendor.profiles.prod.{key} should be {shape}.", refused.Message);
    }

    [TestMethod]
    public void A_choice_of_one_is_named_alone() =>
        Assert.EndsWith("should be a.", Assert.ThrowsExactly<ConfigException>(() => Profiles.Tables()[1].OneOf("kind", ["a"])).Message);

    [TestMethod]
    public void Text_that_is_not_text_is_refused() =>
        Assert.AreEqual("settings.bad.field", Assert.ThrowsExactly<ConfigException>(() => Profiles.Tables()[1].Text("n")).Code);

    [TestMethod]
    public void A_missing_key_and_one_the_app_does_not_know_are_named()
    {
        ConfigException missing = Assert.ThrowsExactly<ConfigException>(() => Profiles.Tables()[0].Required("tenant"));
        ConfigException missingAtTop = Assert.ThrowsExactly<ConfigException>(() => File.Required("tenant"));
        ConfigException unknown = Assert.ThrowsExactly<ConfigException>(() => Profiles.Tables()[0].AllowOnly(["id", "site", "on"]));

        Assert.AreEqual("In the settings file, vendor.profiles.dev has no tenant.", missing.Message);
        Assert.AreEqual("In the settings file, the top level has no tenant.", missingAtTop.Message);
        Assert.AreEqual("The settings file settings.json has a key the app does not know: vendor.profiles.dev.kind.", unknown.Message);
    }

    [TestMethod]
    public void A_key_another_tool_reads_is_let_be()
    {
        Profiles.Tables()[0].AllowOnly(["id", "site", "on"], letBe: ["kind"]);
        File.AllowOnly(["vendor", "flat"]);
    }

    [TestMethod]
    public void What_should_be_a_table_and_is_not_says_so()
    {
        Assert.AreEqual("settings.not.table", Assert.ThrowsExactly<ConfigException>(() => File.Table("flat")).Code);
        Assert.AreEqual("settings.not.table", Assert.ThrowsExactly<ConfigException>(File.Tables).Code);
    }

    [TestMethod]
    public void A_key_given_twice_is_refused() =>
        Assert.AreEqual("settings.twice", Assert.ThrowsExactly<ConfigException>(() => SettingsFile.Parse("""{"p":{"a":{},"a":{}}}""", "s").Table("p")!.Tables()).Code);

    private static object? Read(SettingsTable table, string key) => key switch
    {
        "id" => table.Id(key),
        "site" => table.Https(key),
        "on" => table.Flag(key),
        _ => table.OneOf(key, ["a", "b", "c"]),
    };
}
