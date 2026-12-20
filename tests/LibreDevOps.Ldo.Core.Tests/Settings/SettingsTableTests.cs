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
        Assert.AreEqual($"Settings file: vendor.profiles.prod.{key} must be {shape}.", refused.Message);
    }

    [TestMethod]
    public void A_choice_of_one_is_named_alone() =>
        Assert.EndsWith("must be a.", Assert.ThrowsExactly<ConfigException>(() => Profiles.Tables()[1].OneOf("kind", ["a"])).Message);

    [TestMethod]
    public void Text_that_is_not_text_is_refused() =>
        Assert.AreEqual("settings.bad.field", Assert.ThrowsExactly<ConfigException>(() => Profiles.Tables()[1].Text("n")).Code);

    [TestMethod]
    public void A_missing_key_and_one_the_app_does_not_know_are_named()
    {
        ConfigException missing = Assert.ThrowsExactly<ConfigException>(() => Profiles.Tables()[0].Required("tenant"));
        ConfigException missingAtTop = Assert.ThrowsExactly<ConfigException>(() => File.Required("tenant"));
        ConfigException unknown = Assert.ThrowsExactly<ConfigException>(() => Profiles.Tables()[0].AllowOnly(["id", "site", "on"]));

        Assert.AreEqual("Settings file: vendor.profiles.dev is missing tenant.", missing.Message);
        Assert.AreEqual("Settings file: the top level is missing tenant.", missingAtTop.Message);
        Assert.AreEqual("Settings file settings.json: unknown key vendor.profiles.dev.kind.", unknown.Message);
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

    [TestMethod]
    public void Lists_of_text_lines_and_lists_of_tables_are_read_with_each_tables_place_in_its_name()
    {
        SettingsTable table = SettingsFile.Parse("""
            {"r":{"after":["a","b"],"one":"x | take 1","many":["T","| take 1"],"steps":[{"id":"a"},{"id":"b"}]}}
            """, "s").Table("r")!;

        Assert.AreEqual("a b", string.Join(' ', table.TextList("after")!));
        Assert.AreEqual(("x | take 1", "T\n| take 1"), (table.Lines("one"), table.Lines("many")));
        IReadOnlyList<SettingsTable> steps = table.TableList("steps")!;
        Assert.AreEqual(("r.steps[0]", "steps[1]", "b"), (steps[0].Name, steps[1].Key, steps[1].Text("id")));
        Assert.AreEqual((null, null, null), (table.TextList("none"), table.Lines("none"), table.TableList("none")));
    }

    [TestMethod]
    [DataRow("""{"k":"a"}""", "TextList", "a list of text")]
    [DataRow("""{"k":["a",1]}""", "TextList", "a list of text")]
    [DataRow("""{"k":7}""", "Lines", "text, or a list of lines")]
    [DataRow("""{"k":["a",{}]}""", "Lines", "text, or a list of lines")]
    [DataRow("""{"k":{}}""", "TableList", "a list of objects")]
    public void A_list_in_the_wrong_shape_is_named_in_full(string json, string read, string shape)
    {
        SettingsTable table = SettingsFile.Parse($$"""{"r":{{json}}}""", "s").Table("r")!;

        Action reading = read switch
        {
            "TextList" => () => _ = table.TextList("k"),
            "Lines" => () => _ = table.Lines("k"),
            _ => () => _ = table.TableList("k"),
        };

        ConfigException wrong = Assert.ThrowsExactly<ConfigException>(reading);

        Assert.AreEqual($"Settings file: r.k must be {shape}.", wrong.Message);
    }

    [TestMethod]
    public void An_item_of_a_list_of_tables_that_is_not_one_is_named_by_its_place() =>
        Assert.Contains("r.steps[1] must be an object", Assert.ThrowsExactly<ConfigException>(() => SettingsFile.Parse("""{"r":{"steps":[{},"x"]}}""", "s").Table("r")!.TableList("steps")).Message);

    [TestMethod]
    public void A_table_of_text_is_read_by_key_in_the_files_order_and_anything_else_in_it_is_named()
    {
        SettingsTable query = SettingsFile.Parse("""{"q":{"site":"{site}","date":"","$top":"10"}}""", "s").Table("q")!;

        Assert.AreEqual("site={site} date= $top=10", string.Join(' ', query.Texts().Select(pair => $"{pair.Key}={pair.Value}")));
        Assert.AreEqual(
            "Settings file: q.top must be text.",
            Assert.ThrowsExactly<ConfigException>(() => SettingsFile.Parse("""{"q":{"top":10}}""", "s").Table("q")!.Texts()).Message);
        Assert.AreEqual("settings.twice", Assert.ThrowsExactly<ConfigException>(() => SettingsFile.Parse("""{"q":{"a":"1","a":"2"}}""", "s").Table("q")!.Texts()).Code);
    }

    private static object? Read(SettingsTable table, string key) => key switch
    {
        "id" => table.Id(key),
        "site" => table.Https(key),
        "on" => table.Flag(key),
        _ => table.OneOf(key, ["a", "b", "c"]),
    };
}
