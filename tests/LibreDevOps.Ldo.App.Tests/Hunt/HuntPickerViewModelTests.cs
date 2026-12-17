using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class HuntPickerViewModelTests
{
    private static readonly HuntChoice Alerts = new("Alerts in the last 24 hours", "Team query", "Every alert since yesterday.", "AlertInfo | take 10", IsEarlier: false);
    private static readonly HuntChoice Admins = new("New local administrators", "In Windows 11 daily checks", "Accounts added to Administrators.", "DeviceEvents | take 5", IsEarlier: false);
    private static readonly HuntChoice Earlier = new("DeviceInfo", "Recent, 09:31, 4 rows", string.Empty, "DeviceInfo | take 4", IsEarlier: true);

    [TestMethod]
    public void Every_word_typed_must_be_in_the_name_where_it_comes_from_the_purpose_or_the_query()
    {
        HuntPickerViewModel picker = new([Alerts, Admins, Earlier], string.Empty, _ => { });

        Assert.AreEqual((3, Alerts, string.Empty), (picker.Matches.Count, picker.Selected, picker.NoneText));
        picker.Filter = "windows ADMIN";
        Assert.AreEqual((1, Admins), (picker.Matches.Count, picker.Selected));
        picker.Filter = "recent deviceinfo";
        Assert.AreEqual(Earlier, picker.Matches.Single());
        picker.Filter = "since yesterday";
        Assert.AreEqual(Alerts, picker.Matches.Single());
        picker.Filter = "nothing like it";
        Assert.AreEqual((0, null, AppTexts.HuntPickNoMatch.Format()), (picker.Matches.Count, picker.Selected, picker.NoneText));
        SpokenLines.AssertEachSaysWhatItIs(picker);
    }

    [TestMethod]
    public void The_arrow_keys_move_within_the_list_and_enter_or_a_click_opens_one()
    {
        List<HuntChoice> opened = [];
        HuntPickerViewModel picker = new([Alerts, Admins, Earlier], string.Empty, opened.Add);

        picker.MoveDownCommand.Execute(null);
        picker.MoveDownCommand.Execute(null);
        picker.MoveDownCommand.Execute(null);
        picker.OpenCommand.Execute(null);
        picker.MoveUpCommand.Execute(null);
        picker.OpenCommand.Execute(Alerts);

        Assert.AreEqual(Earlier, opened[0]);
        Assert.AreEqual(Admins, picker.Selected);
        Assert.AreEqual(Alerts, opened[1]);
    }

    [TestMethod]
    public void With_no_hunts_it_says_where_they_come_from_and_a_broken_hunts_table_is_shown()
    {
        List<HuntChoice> opened = [];
        HuntPickerViewModel picker = new([], "Couldn't load team queries from the settings file: broken", opened.Add);

        picker.MoveDownCommand.Execute(null);
        picker.OpenCommand.Execute(null);

        Assert.AreEqual(AppTexts.HuntPickNone.Format(), picker.NoneText);
        Assert.IsTrue(picker.HasProblem);
        Assert.IsEmpty(opened);
    }
}
