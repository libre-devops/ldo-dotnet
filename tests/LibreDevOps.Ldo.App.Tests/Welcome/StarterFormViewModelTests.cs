using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Welcome;

namespace LibreDevOps.Ldo.App.Tests.Welcome;

[TestClass]
public sealed class StarterFormViewModelTests : IDisposable
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-starter-{Guid.NewGuid():N}");
    private int reloads;
    private string? refusal;

    private string File => Path.Join(folder, "settings", "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void The_preview_follows_what_is_typed_and_the_two_sign_in_choices_are_one_value()
    {
        StarterFormViewModel form = Form();
        List<string?> changed = [];
        form.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        form.TenantId = Tenant;
        form.UseBrowser = true;

        Assert.Contains($"\"tenant_id\": \"{Tenant}\"", form.Preview);
        Assert.Contains("\"auth\": \"interactive\"", form.Preview);
        Assert.IsFalse(form.UseAzureCli);
        form.UseAzureCli = true;
        Assert.IsFalse(form.UseBrowser);
        Assert.IsTrue(changed.Contains(nameof(StarterFormViewModel.Preview)) && changed.Contains(nameof(StarterFormViewModel.UseAzureCli)));
        Assert.AreEqual(("main", File), (form.ProfileName, form.SettingsFile));
    }

    [TestMethod]
    public void A_form_the_reader_would_refuse_writes_nothing_and_says_why()
    {
        StarterFormViewModel form = Form();

        form.WriteCommand.Execute(null);

        Assert.AreEqual("In the settings file, microsoft.profiles.main has no tenant_id.", form.ProblemText);
        Assert.IsTrue(form.HasProblem);
        Assert.IsFalse(System.IO.File.Exists(File));
        Assert.AreEqual(0, reloads);
    }

    [TestMethod]
    public void A_browser_sign_in_with_no_client_is_refused_and_a_jira_site_that_cannot_be_used_too()
    {
        StarterFormViewModel form = Form();
        form.TenantId = Tenant;
        form.UseBrowser = true;
        form.WriteCommand.Execute(null);
        string noClient = form.ProblemText;

        form.UseBrowser = false;
        form.JiraSite = "http://jira.example";
        form.JiraEmail = "a@b.example";
        form.WriteCommand.Execute(null);

        Assert.Contains("client_id", noClient);
        Assert.Contains("atlassian.profiles.main.site", form.ProblemText);
        Assert.IsFalse(System.IO.File.Exists(File));
    }

    [TestMethod]
    public void A_good_form_writes_the_file_with_its_folder_and_opens_the_app_on_it()
    {
        StarterFormViewModel form = Form();
        form.WriteCommand.Execute(null);
        form.TenantId = Tenant;

        form.WriteCommand.Execute(null);

        Assert.AreEqual((1, string.Empty), (reloads, form.ProblemText));
        Assert.AreEqual(Tenant, AppSettings.Load(File).Microsoft.Default?.TenantId);
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
    }

    [TestMethod]
    public void A_file_that_appeared_meanwhile_is_never_written_over()
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, "{}");
        StarterFormViewModel form = Form();
        form.TenantId = Tenant;

        form.WriteCommand.Execute(null);

        Assert.AreEqual("{}", System.IO.File.ReadAllText(File));
        Assert.StartsWith("There is a settings file at ", form.ProblemText);
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
        Assert.AreEqual(0, reloads);
    }

    [TestMethod]
    public void A_folder_that_cannot_be_written_says_so()
    {
        // A file where the folder should be: the folder cannot be made.
        _ = Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(Path.Join(folder, "settings"), "in the way");
        StarterFormViewModel form = Form();
        form.TenantId = Tenant;

        form.WriteCommand.Execute(null);

        Assert.StartsWith("The settings file could not be written to ", form.ProblemText);
        Assert.AreEqual(0, reloads);
    }

    [TestMethod]
    public void A_file_written_but_not_opened_yet_says_why_and_how_to_open_it()
    {
        refusal = "A runbook is running.";
        StarterFormViewModel form = Form();
        form.TenantId = Tenant;

        form.WriteCommand.Execute(null);

        Assert.AreEqual("The settings file is written, but was not read again yet: A runbook is running.", form.ProblemText);
        Assert.IsTrue(System.IO.File.Exists(File));
    }

    private StarterFormViewModel Form() => new(File, () =>
    {
        reloads++;
        return refusal;
    });
}
