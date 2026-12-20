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
    public void A_blank_variable_moves_nothing() =>
        Assert.AreEqual(Path.Join("roam", "ldo-dotnet"), AppFolders.From(_ => "  ", "roam", "here").Settings);

    [TestMethod]
    public void The_person_running_the_app_has_folders() =>
        Assert.EndsWith("settings.json", AppFolders.ForThisUser().SettingsFile);
}
