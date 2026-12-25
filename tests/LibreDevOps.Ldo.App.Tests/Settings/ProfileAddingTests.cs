using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ProfileAddingTests
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private const string Client = "33333333-4444-5555-6666-777777777777";
    private const string Path = "settings.json";

    private static NewProfile Browser(string name = "browser") => new(name, Tenant, Browser: true, Client, string.Empty);

    [TestMethod]
    public void A_profile_goes_after_the_last_one_and_every_other_character_stays_as_it_was()
    {
        string text = $$"""
            {
              // The team's tenant.
              "microsoft": {
                "default_profile": "main",
                "profiles": {
                  "main": { "tenant_id": "{{Tenant}}" } // signs in with az
                }
              },
              "atlassian": { "profiles": {} }
            }
            """;

        string added = ProfileAdding.Into(text, Browser() with { Description = " Contoso, browser " }, Path);

        Assert.AreEqual(
            $$"""
            {
              // The team's tenant.
              "microsoft": {
                "default_profile": "main",
                "profiles": {
                  "main": { "tenant_id": "{{Tenant}}" },
                  "browser": {
                    "tenant_id": "{{Tenant}}",
                    "auth": "interactive",
                    "client_id": "{{Client}}",
                    "description": "Contoso, browser"
                  } // signs in with az
                }
              },
              "atlassian": { "profiles": {} }
            }
            """,
            added);
        ProfileSettings read = AppSettings.From(SettingsFile.Parse(added, Path)).Microsoft;
        Assert.AreEqual(("main", 2, SignInMethod.Interactive, Client), (read.Default?.Name, read.Profiles.Count, read.Profiles[1].Auth, read.Profiles[1].ClientId));
    }

    [TestMethod]
    public void Its_lines_end_and_indent_as_the_files_do()
    {
        string text = "{\r\n\t\"microsoft\": {\r\n\t\t\"profiles\": {\r\n\t\t\t\"main\": {\"tenant_id\": \"" + Tenant + "\"},\r\n\t\t}\r\n\t}\r\n}\r\n";

        string added = ProfileAdding.Into(text, new NewProfile("cli", Tenant, Browser: false, Client, string.Empty), Path);

        Assert.AreEqual(
            "{\r\n\t\"microsoft\": {\r\n\t\t\"profiles\": {\r\n\t\t\t\"main\": {\"tenant_id\": \"" + Tenant + "\"},\r\n\t\t\t\"cli\": {\r\n\t\t\t\t\"tenant_id\": \"" + Tenant + "\",\r\n\t\t\t\t\"auth\": \"azure-cli\"\r\n\t\t\t},\r\n\t\t}\r\n\t}\r\n}\r\n",
            added);
    }

    [TestMethod]
    public void Empty_profiles_get_the_profile_inside_their_braces()
    {
        string added = ProfileAdding.Into("{\"microsoft\": {\"profiles\": {}}}", Browser(), Path);

        Assert.AreEqual(
            $$$$"""
            {"microsoft": {"profiles": {
              "browser": {
                "tenant_id": "{{{{Tenant}}}}",
                "auth": "interactive",
                "client_id": "{{{{Client}}}}"
              }
            }}}
            """.ReplaceLineEndings("\n"),
            added);
    }

    [TestMethod]
    public void Keys_named_like_the_sections_elsewhere_are_passed_over()
    {
        string text = $$"""
            {
              "atlassian": { "profiles": {} },
              "microsoft": { "default_profile": "main", "profiles": { "main": { "tenant_id": "{{Tenant}}" } } }
            }
            """;

        ProfileSettings read = AppSettings.From(SettingsFile.Parse(ProfileAdding.Into(text, Browser(), Path), Path)).Microsoft;

        Assert.AreEqual("main,browser", string.Join(",", read.Profiles.Select(each => each.Name)));
    }

    [TestMethod]
    public void A_name_that_is_taken_is_refused_with_the_file_left_alone()
    {
        string text = $$"""{"microsoft": {"profiles": {"browser": {"tenant_id": "{{Tenant}}"} } } }""";

        ConfigException error = Assert.ThrowsExactly<ConfigException>(() => ProfileAdding.Into(text, Browser(" browser "), Path));

        Assert.AreEqual("A profile called browser is in the settings file already.", error.Message);
    }

    [TestMethod]
    public void What_the_reader_would_refuse_is_refused_with_its_words()
    {
        string text = $$"""{"microsoft": {"profiles": {"main": {"tenant_id": "{{Tenant}}"} } } }""";

        ConfigException noClient = Assert.ThrowsExactly<ConfigException>(() => ProfileAdding.Into(text, Browser() with { ClientId = " " }, Path));
        ConfigException badName = Assert.ThrowsExactly<ConfigException>(() => ProfileAdding.Into(text, Browser("not a name"), Path));
        ConfigException unreadable = Assert.ThrowsExactly<ConfigException>(() => ProfileAdding.Into("{\"microsoft\": ", Browser(), Path));

        Assert.Contains("client_id", noClient.Message);
        Assert.Contains("not a name", badName.Message);
        Assert.Contains(Path, unreadable.Message);
    }

    [TestMethod]
    public void A_file_with_no_profiles_to_add_to_is_refused()
    {
        foreach (string text in new[] { "{}", "{\"microsoft\": {}}", "{\"atlassian\": {\"profiles\": {}}}" })
        {
            ConfigException error = Assert.ThrowsExactly<ConfigException>(() => ProfileAdding.Into(text, Browser(), Path));

            Assert.AreEqual($"Couldn't find where to add the profile in {Path}.", error.Message, text);
        }
    }

    [TestMethod]
    public void The_text_a_form_shows_is_the_profile_alone()
    {
        Assert.AreEqual(
            $$"""
            "work": {
              "tenant_id": "{{Tenant}}",
              "auth": "azure-cli",
              "description": "Contoso"
            }
            """.ReplaceLineEndings(),
            ProfileAdding.Text(new NewProfile(" work ", Tenant, Browser: false, Client, "Contoso")));
    }
}
