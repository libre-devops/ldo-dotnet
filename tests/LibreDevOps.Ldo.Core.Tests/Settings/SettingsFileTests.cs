using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;

namespace LibreDevOps.Ldo.Core.Tests.Settings;

[TestClass]
public sealed class SettingsFileTests
{
    [TestMethod]
    public void Comments_and_trailing_commas_are_read_as_a_person_writes_them()
    {
        SettingsTable file = SettingsFile.Parse("""
            {
              // Which site.
              "site": "https://contoso.example",
            }
            """, "settings.json");

        Assert.AreEqual(("settings.json", string.Empty, "https://contoso.example"), (file.File, file.Name, file.Text("site")));
    }

    [TestMethod]
    [DataRow("[1]", "settings.not.table")]
    [DataRow("""{"a":""", "settings.unreadable")]
    public void What_is_not_a_json_object_is_refused(string json, string code) =>
        Assert.AreEqual(code, Assert.ThrowsExactly<ConfigException>(() => SettingsFile.Parse(json, "s")).Code);

    [TestMethod]
    public void A_file_that_is_not_there_is_empty_and_a_folder_where_it_should_be_cannot_be_read()
    {
        string folder = Path.Join(Path.GetTempPath(), $"ldo-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        try
        {
            Assert.IsNull(SettingsFile.Load(Path.Join(folder, "settings.json")).Text("a"));
            Assert.IsNull(SettingsFile.Load(Path.Join(folder, "no-such-folder", "settings.json")).Text("a"));

            string file = Path.Join(folder, "settings.json");
            File.WriteAllText(file, """{"a":"b"}""");
            Assert.AreEqual("b", SettingsFile.Load(file).Text("a"));

            ConfigException unreadable = Assert.ThrowsExactly<ConfigException>(() => SettingsFile.Load(folder));
            Assert.AreEqual("settings.unreadable", unreadable.Code);
            Assert.IsNotNull(unreadable.Hint);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
