using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class AddProfileViewModelTests : IDisposable
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private const string Client = "33333333-4444-5555-6666-777777777777";
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-add-profile-{Guid.NewGuid():N}");
    private readonly TenantProfile main = new("main", Tenant, SignInMethod.AzureCli, Cloud.Public) { Description = "Contoso" };
    private int reloads;
    private string? refusal;

    private string File => Path.Join(folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void The_profiles_are_listed_with_how_they_sign_in_and_which_is_open()
    {
        TenantProfile browser = new("browser", Tenant, SignInMethod.Interactive, Cloud.Public) { ClientId = Client };

        AddProfileViewModel profiles = Profiles([main, browser]);

        Assert.AreEqual(new ProfileRow("main", "Azure CLI sign-in", "Contoso", IsCurrent: true), profiles.Profiles[0]);
        Assert.AreEqual(new ProfileRow("browser", "Browser sign-in", string.Empty, IsCurrent: false), profiles.Profiles[1]);
        Assert.IsTrue(profiles.Profiles[0].HasDescription && !profiles.Profiles[1].HasDescription);
        Assert.IsTrue(profiles.IsClosed && !profiles.IsOpen);
    }

    [TestMethod]
    public void The_form_opens_as_a_browser_sign_in_on_the_open_tenant_with_a_name_not_taken()
    {
        TenantProfile taken = new("browser", Tenant, SignInMethod.Interactive, Cloud.Public) { ClientId = Client };
        AddProfileViewModel profiles = Profiles([main, taken, taken with { Name = "browser-2" }]);
        profiles.Description = "left from before";

        profiles.OpenCommand.Execute(null);

        Assert.AreEqual(("browser-3", Tenant, true, false, string.Empty), (profiles.ProfileName, profiles.TenantId, profiles.UseBrowser, profiles.UseAzureCli, profiles.Description));
        Assert.IsTrue(profiles.IsOpen && !profiles.IsClosed);
        Assert.Contains("\"auth\": \"interactive\"", profiles.Preview);
        profiles.UseAzureCli = true;
        Assert.Contains("\"auth\": \"azure-cli\"", profiles.Preview);
    }

    [TestMethod]
    public void Adding_writes_the_profile_into_the_file_and_reloads_the_settings()
    {
        Write($$"""{"microsoft": {"default_profile": "main", "profiles": {"main": {"tenant_id": "{{Tenant}}"} } } }""");
        AddProfileViewModel profiles = Profiles([main]);
        profiles.OpenCommand.Execute(null);
        profiles.ClientId = Client;

        profiles.AddCommand.Execute(null);

        ProfileSettings read = AppSettings.Load(File).Microsoft;
        Assert.AreEqual(("main", "browser", Client), (read.Default?.Name, read.Profiles[1].Name, read.Profiles[1].ClientId));
        Assert.AreEqual((1, false), (reloads, profiles.HasProblem));
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
    }

    [TestMethod]
    public void What_the_reader_would_refuse_leaves_the_file_alone_and_says_why()
    {
        string text = $$"""{"microsoft": {"profiles": {"main": {"tenant_id": "{{Tenant}}"} } } }""";
        Write(text);
        AddProfileViewModel profiles = Profiles([main]);
        profiles.OpenCommand.Execute(null);

        profiles.AddCommand.Execute(null);

        Assert.Contains("client_id", profiles.ProblemText);
        Assert.IsTrue(profiles.HasProblem && profiles.ProblemHint.Length > 0);
        Assert.AreEqual((text, 0), (System.IO.File.ReadAllText(File), reloads));
        profiles.CancelCommand.Execute(null);
        Assert.IsFalse(profiles.HasProblem || profiles.IsOpen);
    }

    [TestMethod]
    public void A_file_that_has_gone_is_said_and_nothing_is_reloaded()
    {
        AddProfileViewModel profiles = Profiles([main]);
        profiles.OpenCommand.Execute(null);
        profiles.ClientId = Client;

        profiles.AddCommand.Execute(null);

        Assert.StartsWith($"Couldn't add the profile to {File}: ", profiles.ProblemText);
        Assert.AreEqual(0, reloads);
    }

    [TestMethod]
    public void A_reload_that_is_refused_is_said_with_the_profile_kept()
    {
        Write($$"""{"microsoft": {"profiles": {"main": {"tenant_id": "{{Tenant}}"} } } }""");
        refusal = "Hunt is running.";
        AddProfileViewModel profiles = Profiles([main]);
        profiles.OpenCommand.Execute(null);
        profiles.ClientId = Client;

        profiles.AddCommand.Execute(null);

        Assert.AreEqual("Added the profile, but couldn't reload settings: Hunt is running.", profiles.ProblemText);
        Assert.AreEqual(2, AppSettings.Load(File).Microsoft.Profiles.Count);
    }

    private AddProfileViewModel Profiles(IReadOnlyList<TenantProfile> profiles) => new(File, profiles, main, () =>
    {
        reloads++;
        return refusal;
    });

    private void Write(string text)
    {
        _ = Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(File, text);
    }
}
