using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class AppFoldersTests
{
    [TestMethod]
    public void The_settings_roam_and_the_sign_ins_stay_on_the_machine()
    {
        AppFolders folders = AppFolders.From(_ => null, Path.Join("roam"), Path.Join("here"));

        Assert.AreEqual(Path.Join("roam", "ldo-dotnet", "settings.json"), folders.SettingsFile);
        Assert.AreEqual(Path.Join("here", "ldo-dotnet", "sign-ins"), folders.SignIns);
        Assert.AreEqual(Path.Join("here", "ldo-dotnet", "crashes"), folders.Crashes);
        Assert.AreEqual(Path.Join("here", "ldo-dotnet", "look.json"), folders.LookFile);
        Assert.AreEqual(Path.Join("here", "ldo-dotnet", "steps-off.json"), folders.TurnedOffFile);
        Assert.AreEqual(Path.Join("here", "ldo-dotnet", "schedules.json"), folders.SchedulesFile);
        Assert.AreEqual(Path.Join("here", "ldo-dotnet", "shift-start.json"), folders.ShiftStartFile);
        Assert.AreEqual(Path.Join("roam", "ldo-dotnet", "kql-parser.json"), folders.KqlParserFile);
    }

    [TestMethod]
    public void One_variable_moves_both_under_one_folder()
    {
        AppFolders folders = AppFolders.From(name => name == AppFolders.HomeVariable ? Path.Join("stick") : null, "roam", "here");

        Assert.AreEqual(Path.Join("stick", "settings", "settings.json"), folders.SettingsFile);
        Assert.AreEqual(Path.Join("stick", "local", "sign-ins"), folders.SignIns);
        Assert.AreEqual(Path.Join("stick", "local", "crashes"), folders.Crashes);
    }

    [TestMethod]
    public void An_app_run_from_a_windows_package_keeps_everything_in_the_packages_own_folder()
    {
        AppFolders folders = AppFolders.From(_ => null, "roam", "here", "Example.Tool_0a1b2c3d4e5f6");
        string own = Path.Join("here", "Packages", "Example.Tool_0a1b2c3d4e5f6", "LocalCache");

        Assert.AreEqual(Path.Join(own, "Roaming", "ldo-dotnet", "settings.json"), folders.SettingsFile);
        Assert.AreEqual(Path.Join(own, "Roaming", "ldo-dotnet", "my-runbooks.json"), folders.OwnRunbooksFile);
        Assert.AreEqual(Path.Join(own, "Local", "ldo-dotnet", "sign-ins"), folders.SignIns);
        Assert.AreEqual(Path.Join(own, "Local", "ldo-dotnet", "crashes"), folders.Crashes);
    }

    [TestMethod]
    public void The_variable_moves_a_packaged_apps_folders_too()
    {
        AppFolders folders = AppFolders.From(name => name == AppFolders.HomeVariable ? Path.Join("stick") : null, "roam", "here", "Example.Tool_0a1b2c3d4e5f6");

        Assert.AreEqual(Path.Join("stick", "settings", "settings.json"), folders.SettingsFile);
        Assert.AreEqual(Path.Join("stick", "local", "crashes"), folders.Crashes);
    }

    [TestMethod]
    public void No_package_name_is_the_same_as_none() =>
        Assert.AreEqual(Path.Join("roam", "ldo-dotnet"), AppFolders.From(_ => null, "roam", "here", string.Empty).Settings);

    [TestMethod]
    public void A_blank_variable_moves_nothing() =>
        Assert.AreEqual(Path.Join("roam", "ldo-dotnet"), AppFolders.From(_ => "  ", "roam", "here").Settings);

    [TestMethod]
    public void The_person_running_the_app_has_folders() =>
        Assert.EndsWith("settings.json", AppFolders.ForThisUser().SettingsFile);
}
