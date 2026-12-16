using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;
using Condition = System.Windows.Automation.Condition;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// What a screen reader is told: every control a person can press, type into, tick or choose says
// what it is. A box with only a hint drawn in it, or a button with only an icon, says nothing.
[TestClass]
public sealed class AccessibilityTests : DemoTest
{
    private static readonly ControlType[] Controls =
    [
        ControlType.Button, ControlType.Edit, ControlType.CheckBox, ControlType.RadioButton, ControlType.ComboBox,
        ControlType.Hyperlink, ControlType.MenuItem, ControlType.TabItem, ControlType.Slider, ControlType.SplitButton,
    ];

    [TestMethod]
    public void Every_control_on_every_page_has_a_name_a_screen_reader_can_say()
    {
        List<string> nameless = [];
        foreach (string page in App.Names("RailPage"))
        {
            App.Invoke(App.Line("RailPage", page), $"showing {page}");
            Thread.Sleep(600);
            foreach (string control in Nameless(App.Window))
            {
                nameless.Add($"{page}: {control}");
            }
        }

        Assert.IsEmpty(nameless, $"Controls with no name:{Environment.NewLine}{string.Join(Environment.NewLine, nameless.Distinct())}");
    }

    // The window's controls with no name, by kind and automation id, leaving out a scroll bar's own
    // parts, which Windows names for itself.
    private static List<string> Nameless(AutomationElement window)
    {
        Condition kinds = new OrCondition([.. Controls.Select(kind => new PropertyCondition(AutomationElement.ControlTypeProperty, kind))]);
        List<string> found = [];
        foreach (AutomationElement control in window.FindAll(TreeScope.Descendants, kinds))
        {
            AutomationElement.AutomationElementInformation about = control.Current;
            if (string.IsNullOrWhiteSpace(about.Name) && !about.IsOffscreen && !InScrollBar(control))
            {
                found.Add($"{about.ControlType.ProgrammaticName.Replace("ControlType.", string.Empty, StringComparison.Ordinal)} #{about.AutomationId} ({about.ClassName}) at {about.BoundingRectangle}, tip '{about.HelpText}'");
            }
        }

        return found;
    }

    private static bool InScrollBar(AutomationElement control)
    {
        AutomationElement? parent = TreeWalker.ControlViewWalker.GetParent(control);
        return parent is not null && parent.Current.ControlType == ControlType.ScrollBar;
    }
}
