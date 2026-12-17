using System.IO;
using System.Windows;
using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

[TestClass]
public sealed class BuilderTests : DemoTest
{
    // Every kind in Steps to add, as it lists them: a kind added later must be added here too.
    private static readonly string[] Blocks = ["Sign in", "Activate PIM role", "Check incidents", "Check alerts", "Check stale devices", "Check expiry", "Check approvals", "Run hunting query", "Check stale tables", "Check Defender for Cloud", "List PIM roles", "Check Jira API token", "Add Jira comment", "Create Jira issue"];

    [TestMethod]
    public void Each_step_clicked_in_steps_to_add_adds_one_step_and_a_second_sign_in_none()
    {
        OpenBuilder();
        CollectionAssert.AreEquivalent(Blocks, App.Names("BuilderBlock"), "Steps to add lists a kind this test does not click.");
        foreach (string block in Blocks)
        {
            int before = Steps();
            Click(block);
            App.WaitUntil(() => Steps() > before, $"a step added for {block}");
            Thread.Sleep(800);
            Assert.AreEqual(before + 1, Steps(), $"Clicking {block} added more than one step.");
            if (block == "Add Jira comment")
            {
                Picture("jira-clicked");
            }
        }

        int now = Steps();
        Click("Sign in");
        Thread.Sleep(800);
        Assert.AreEqual(now, Steps(), "A runbook has one sign-in, first.");
    }

    [TestMethod]
    public void Record_in_jira_dragged_into_the_runbook_adds_one_step()
    {
        OpenBuilder();
        Click("Sign in");
        App.WaitUntil(() => Steps() == 1, "the sign-in step to drop under");
        int before = Steps();
        AutomationElement block = App.InSight(Block("Add Jira comment"));
        block.SetFocus();
        Rect first = App.InSight(App.FindAll(DemoApp.Id("BuilderStepRemove"))[0]).Current.BoundingRectangle;

        App.Drag(DemoApp.Centre(block), new Point(first.Left - 160, first.Top + (first.Height / 2)), "dragging Record in Jira under the sign-in");
        App.WaitUntil(() => Steps() > before, "the step dropped in");
        Thread.Sleep(1000);

        Picture("jira-dropped");
        Assert.AreEqual(before + 1, Steps(), "Dropping Record in Jira added more than one step.");
    }

    // The chips under a step opened set what it runs only if, and its card says so.
    [TestMethod]
    public void A_step_set_to_run_only_if_check_alerts_found_some_says_so_on_its_card()
    {
        OpenBuilder();
        foreach (string block in new[] { "Sign in", "Check alerts", "Check approvals" })
        {
            int before = Steps();
            Click(block);
            App.WaitUntil(() => Steps() > before, $"a step added for {block}");
            Thread.Sleep(800);
        }

        App.Press("2. Check alerts");
        App.WaitUntil(() => OnlyIfLines() == "Runs only if Check alerts has results", "the card's Only if line");
        App.Press("No results");
        App.WaitUntil(() => OnlyIfLines() == "Runs only if Check alerts has no results", "the card's line saying has no results");
        Picture("only-if");

        App.Press("Always");
        App.WaitUntil(() => OnlyIfLines().Length == 0, "the card's Only if line gone");
    }

    // A hunt given the devices the alerts check found: the chips under it choose the column, Add
    // lists it, and its cross takes it out.
    [TestMethod]
    public void A_hunt_is_given_the_device_column_of_check_alerts_and_it_is_taken_out_again()
    {
        OpenBuilder();
        foreach (string block in new[] { "Check alerts", "Run hunting query" })
        {
            int before = Steps();
            Click(block);
            App.WaitUntil(() => Steps() > before, $"a step added for {block}");
            Thread.Sleep(800);
        }

        App.Press("Device");
        Press("BuilderUseAdd", "adding the list");
        App.WaitUntil(() => App.FindAll(DemoApp.Id("BuilderUseRemove")).Count == 1, "the list given to the hunt");
        Picture("use");

        Press("BuilderUseRemove", "taking the list out");
        App.WaitUntil(() => App.FindAll(DemoApp.Id("BuilderUseRemove")).Count == 0, "the list taken out");
    }

    // A device asked for at Run: Add lists it under its name, and its cross takes it out.
    [TestMethod]
    public void A_runbook_is_set_to_ask_for_a_device_at_run_and_it_is_taken_out_again()
    {
        OpenBuilder();
        Press("BuilderAskOpen", "opening the form to ask for something");
        Press("BuilderAskAdd", "asking for a device");
        App.WaitUntil(() => App.FindAll(DemoApp.Id("BuilderAskLine")).Count == 1, "the device listed");
        Assert.AreEqual("device: Device", App.Find(DemoApp.Id("BuilderAskLine"), "the device line").Current.Name);
        Picture("asks");

        Press("BuilderAskRemove", "taking the device out");
        App.WaitUntil(() => App.FindAll(DemoApp.Id("BuilderAskLine")).Count == 0, "the device taken out");
    }

    // A step that raises a Jira issue, added after a check: its project picked from Jira's, and Task its kind until changed.
    [TestMethod]
    public void A_step_raising_a_jira_issue_is_added_after_a_check_and_given_a_project()
    {
        OpenBuilder();
        foreach (string block in new[] { "Check alerts", "Create Jira issue" })
        {
            int before = Steps();
            Click(block);
            App.WaitUntil(() => Steps() > before, $"a step added for {block}");
            Thread.Sleep(800);
        }

        Pick("BuilderJiraProject", "SOC, Security Operations");
        AutomationElement type = App.Find(DemoApp.Id("BuilderJiraType"), "the issue type list");
        App.WaitUntil(() => Picked(type) == "Task", "Task picked as the issue type");
        Picture("raise");
    }

    // The role is picked from those the profile is eligible for, never typed.
    [TestMethod]
    public void A_pim_step_picks_its_role_from_the_eligible_roles()
    {
        OpenBuilder();
        Click("Activate PIM role");
        App.WaitUntil(() => Steps() == 1, "the PIM step added");

        Pick("BuilderPimRole", "owner of Contoso Platform Admins, Groups");

        _ = App.Find(DemoApp.Named("Activates owner (Contoso Platform Admins) in PIM for Groups"), "the step's summary");
        Picture("pim-role");
    }

    // Saved, the note in the corner offers the runbook's own page, and its Open button shows it.
    [TestMethod]
    public void A_runbook_saved_is_opened_from_the_note_that_says_so()
    {
        OpenBuilder();
        Click("Check alerts");
        App.WaitUntil(() => Steps() == 1, "the check added");
        AutomationElement name = App.InSight(App.Find(DemoApp.Id("BuilderName"), "the name box"));
        App.Click(DemoApp.Centre(name), "clicking into the name box");
        _ = App.WaitForKeyboard("BuilderName");
        App.Type("Alerts at noon", "naming the runbook");
        App.WaitUntil(() => NameTyped() == "Alerts at noon", "the name typed");

        App.Press("Save");
        Press("NoteOpen", "opening the runbook from the note");

        _ = App.Find(DemoApp.All(DemoApp.Of(ControlType.Button), DemoApp.Named("Run Alerts at noon")), "the runbook's own page");
        Picture("opened-from-note");
    }

    // Through Windows' own Save and Open dialogs, typed into as a person types a path.
    [TestMethod]
    public void A_runbook_exported_to_a_file_through_windows_dialog_imports_again_as_it_was()
    {
        string file = Path.Join(Path.GetTempPath(), $"ldo-ui-export-{Guid.NewGuid():N}.json");
        try
        {
            OpenBuilder();
            // In Yours: the rail has a line of the same name.
            AutomationElement yours = App.Find(DemoApp.Id("Yours"), "Yours");
            AutomationElement daily = App.InSight(App.FindIn(yours, DemoApp.All(DemoApp.Of(ControlType.DataItem), DemoApp.Named("Windows 11 daily checks")), "the daily checks in Yours"));
            App.Click(DemoApp.Centre(daily), "opening the daily checks");
            App.WaitUntil(() => NameTyped() == "Windows 11 daily checks", "the daily checks open");
            App.Press("JSON");
            App.Press("Export...");
            _ = App.WaitForKeyboard("1001");
            App.Type(file, "typing where to save it");
            App.Keys("{ENTER}", "saving");
            App.WaitUntil(() => File.Exists(file), "the file written");
            StringAssert.Contains(File.ReadAllText(file), "\"Windows 11 daily checks\"", StringComparison.Ordinal);

            // Back to the blocks, where Yours is.
            App.Press("JSON");
            App.Press("New runbook");
            App.WaitUntil(() => NameTyped().Length == 0, "a new runbook");
            App.Press("Import...");
            _ = App.WaitForKeyboard("1148");
            App.Type(file, "typing the file to open");
            App.Keys("{ENTER}", "opening it");
            App.WaitUntil(() => NameTyped() == "Windows 11 daily checks", "the runbook imported");
            Assert.AreEqual(7, Steps(), "The runbook imported has its seven steps.");
            Picture("imported");
        }
        finally
        {
            File.Delete(file);
        }
    }

    // A button by its id, pressed with the mouse once it is in sight.
    private void Press(string id, string step)
    {
        AutomationElement button = App.InSight(App.Find(DemoApp.Id(id), $"the button {id}"));
        button.SetFocus();
        App.Click(DemoApp.Centre(button), step);
    }

    // A choice in a list: opened with the mouse, then the choice clicked once it is in sight.
    private void Pick(string id, string choice)
    {
        AutomationElement box = App.InSight(App.Find(DemoApp.Id(id), $"the list {id}"));
        App.Click(DemoApp.Centre(box), $"opening the list {id}");
        AutomationElement item = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.ListItem), DemoApp.Named(choice)), $"'{choice}' in the list {id}"));
        App.Click(DemoApp.Centre(item), $"picking {choice}");
        App.WaitUntil(() => Picked(box) == choice, $"{choice} picked");
    }

    // What a list has picked, as a screen reader says it.
    private static string Picked(AutomationElement box) =>
        box.TryGetCurrentPattern(SelectionPattern.Pattern, out object pattern) && ((SelectionPattern)pattern).Current.GetSelection() is [AutomationElement chosen, ..]
            ? chosen.Current.Name
            : string.Empty;

    // A new runbook, with no steps.
    private void OpenBuilder()
    {
        App.Invoke(App.Line("RailPage", "My runbooks"), "opening My runbooks");
        _ = Block("Sign in");
        Assert.AreEqual(0, Steps(), "The builder opens on a new runbook.");
    }

    // Clicked with the mouse, as a person would: the drag that starts from the same press is what can go wrong.
    private void Click(string block)
    {
        AutomationElement button = App.InSight(Block(block));
        button.SetFocus();
        App.Click(DemoApp.Centre(button), $"clicking {block}");
    }

    // The runbook's name, as typed in its box.
    private string NameTyped() =>
        App.Find(DemoApp.Id("BuilderName"), "the name box").GetCurrentPattern(ValuePattern.Pattern) is ValuePattern value ? value.Current.Value : string.Empty;

    // A kind of step in Steps to add.
    private AutomationElement Block(string name) => App.Find(DemoApp.All(DemoApp.Id("BuilderBlock"), DemoApp.Named(name)), $"the step '{name}' in Steps to add");

    private int Steps() => App.FindAll(DemoApp.Id("BuilderStepRemove")).Count;

    // What the steps' cards say they run only if; a card that always runs shows no line.
    private string OnlyIfLines() => string.Join('|', App.FindAll(DemoApp.Id("BuilderOnlyIfLine")).Select(line => line.Current.Name));
}
