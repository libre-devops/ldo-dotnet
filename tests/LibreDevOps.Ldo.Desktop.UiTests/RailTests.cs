using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

[TestClass]
public sealed class RailTests : DemoTest
{
    private const string DailyChecks = "Windows 11 daily checks";
    private const string Handover = "Friday handover";

    [TestMethod]
    public void Every_page_on_the_rail_opens_and_every_group_closes_and_opens_again()
    {
        List<string> pages = App.Names("RailPage");
        Assert.IsGreaterThan(15, pages.Count);
        foreach (string page in pages)
        {
            App.Invoke(App.Line("RailPage", page), $"showing {page}");
        }

        foreach (string group in App.Names("RailGroup"))
        {
            App.Invoke(App.Line("RailGroup", group), $"closing {group}");
            App.Invoke(App.Line("RailGroup", group), $"opening {group}");
        }
    }

    [TestMethod]
    public void A_runbook_is_pinned_from_its_menu_and_its_menu_then_offers_to_unpin_it()
    {
        // A pinned runbook moves to the top, above My runbooks, and back into its folder when unpinned.
        App.Menu(App.Line("RailPage", Handover), "Pin to the top");
        App.WaitUntil(() => Place(Handover) < Place("My runbooks"), "the runbook pinned to the top");
        Picture("pinned");

        App.Menu(App.Line("RailPage", Handover), "Unpin");
        App.WaitUntil(() => Place(Handover) > Place("My runbooks") && InFolder(Handover, "Weekly"), "the runbook back in Weekly");
    }

    [TestMethod]
    public void My_runbooks_menu_makes_an_empty_folder_named_by_typing()
    {
        App.Menu(App.Line("RailPage", "My runbooks"), "New folder");
        _ = App.WaitForKeyboard("RailFolderName");
        App.Type("Monthly", "naming the folder");
        App.Keys("{ENTER}", "keeping the name");

        _ = App.Line("RailGroup", "Monthly");
        Picture("made");
    }

    [TestMethod]
    public void A_runbook_moved_to_a_new_folder_names_it_by_typing_and_a_name_taken_is_refused_with_a_note()
    {
        App.Menu(App.Line("RailPage", DailyChecks), "Move to a new folder");
        _ = App.WaitForKeyboard("RailFolderName");
        App.Type("Smoke", "naming the folder");
        App.Keys("{ENTER}", "keeping the name");
        App.WaitUntil(() => Lines(DailyChecks).All(line => line.Current.ItemStatus == "Smoke"), "the runbook in the folder named Smoke");

        App.Menu(App.Line("RailGroup", "Smoke"), "Rename");
        _ = App.WaitForKeyboard("RailFolderName");
        App.Type("Weekly", "renaming the folder to one taken");
        App.Keys("{ENTER}", "keeping the name");
        _ = App.Find(DemoApp.Named("There is a folder called Weekly already."), "the note refusing the name");
        Picture("refused");
    }

    [TestMethod]
    public void An_own_runbook_is_edited_or_deleted_from_its_menu()
    {
        App.Menu(App.Line("RailPage", Handover), "Edit");
        App.WaitUntil(() => Name() == Handover, "the runbook open in the builder");

        App.Menu(App.Line("RailPage", DailyChecks), "Delete...");
        App.WaitUntil(() => Name() == DailyChecks, "the runbook to delete open in the builder");
        Picture("delete-asked");
        App.Invoke(App.Find(DemoApp.Named("Delete it"), "the button that deletes it"), "deleting the runbook");
        App.WaitUntil(() => Lines(DailyChecks).Count == 0, "the runbook gone from the rail");
    }

    // The name in the builder's name box.
    private string Name() =>
        App.Find(DemoApp.Id("BuilderName"), "the name box").GetCurrentPattern(ValuePattern.Pattern) is ValuePattern value ? value.Current.Value : string.Empty;

    [TestMethod]
    public void A_runbook_dragged_onto_my_runbooks_comes_out_of_its_folder_and_dragged_onto_the_folder_goes_back()
    {
        App.Drag(Point(Handover, "RailPage"), Point("My runbooks", "RailPage"), "dragging the runbook onto My runbooks");
        App.WaitUntil(() => InFolder(Handover, string.Empty), "the runbook out of Weekly");
        Picture("out");

        App.Drag(Point(Handover, "RailPage"), Point("Weekly", "RailGroup"), "dragging the runbook onto Weekly");
        App.WaitUntil(() => InFolder(Handover, "Weekly"), "the runbook back in Weekly");
        Picture("in");
    }

    // Where to point at a line, once it is in sight.
    private System.Windows.Point Point(string name, string id) => DemoApp.Centre(App.InSight(App.Line(id, name)));

    // Where a page or runbook comes on the rail, from the top.
    private int Place(string name) => App.Names("RailPage").IndexOf(name);

    // The line of a runbook says the folder it is in, or nothing.
    private bool InFolder(string runbook, string folder)
    {
        List<AutomationElement> lines = Lines(runbook);
        return lines.Count == 1 && (lines[0].Current.ItemStatus ?? string.Empty) == folder;
    }

    private List<AutomationElement> Lines(string name) => App.FindAll(DemoApp.All(DemoApp.Id("RailPage"), DemoApp.Named(name)));
}
