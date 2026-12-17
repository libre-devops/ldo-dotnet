using System.Text.RegularExpressions;
using System.Windows.Automation;
using Axe.Windows.Automation;
using Axe.Windows.Automation.Data;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;
using Condition = System.Windows.Automation.Condition;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// What a screen reader is told: every control a person can press, type into, tick or choose says
// what it is. A box with only a hint drawn in it, or a button with only an icon, says nothing.
[TestClass]
public sealed partial class AccessibilityTests : DemoTest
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

    // A line of a list with nothing to say for itself is read out as the type behind it.
    [TestMethod]
    public void Nothing_on_any_page_is_read_out_as_a_types_name()
    {
        List<string> said = [];
        foreach (string page in App.Names("RailPage"))
        {
            App.Invoke(App.Line("RailPage", page), $"showing {page}");
            Thread.Sleep(600);
            foreach (AutomationElement element in App.Window.FindAll(TreeScope.Descendants, Condition.TrueCondition))
            {
                string name = element.Current.Name;
                if (TypeName().IsMatch(name) || RecordText().IsMatch(name))
                {
                    said.Add($"{page}: {element.Current.ControlType.ProgrammaticName} '{name}'");
                }
            }
        }

        Assert.IsEmpty(said, $"Read out as a type's name:{Environment.NewLine}{string.Join(Environment.NewLine, said.Distinct())}");
    }

    // Microsoft's own accessibility rules, as Accessibility Insights runs them, over each page.
    [TestMethod]
    public void Every_page_passes_microsofts_accessibility_rules()
    {
        IScanner scanner = ScannerFactory.CreateScanner(Config.Builder.ForProcessId(App.ProcessId).Build());
        List<string> failed = [];
        Scan(scanner, "maximised", failed);

        // A smaller screen, as CI's runners have, squeezes some parts to nothing.
        App.Size(1024, 720);
        Scan(scanner, "1024 by 720", failed);

        Assert.IsEmpty(failed, $"Accessibility rules broken:{Environment.NewLine}{string.Join(Environment.NewLine, failed.Distinct())}");
    }

    private void Scan(IScanner scanner, string size, List<string> failed)
    {
        foreach (string page in App.Names("RailPage"))
        {
            App.Invoke(App.Line("RailPage", page), $"showing {page}");
            Thread.Sleep(600);
            foreach (WindowScanOutput window in scanner.Scan(new ScanOptions()).WindowScanOutputs)
            {
                foreach (ScanResult error in window.Errors)
                {
                    failed.Add($"{page}, {size}: {error.Rule.ID} on {Describe(error.Element)}: {error.Rule.Description}");
                }
            }
        }
    }

    private static string Describe(ElementInfo element)
    {
        string Property(string name) => element.Properties is not null && element.Properties.TryGetValue(name, out string? value) ? value : string.Empty;
        string under = element.Parent is { } parent ? $" in {Describe(parent)}" : string.Empty;
        if (string.IsNullOrEmpty(Property("ControlType")) && element.Properties is not null)
        {
            // An element with no kind at all: everything it says of itself, to find it by.
            under += $" [{string.Join("; ", element.Properties.Select(pair => $"{pair.Key}={pair.Value}"))}]";
        }

        return $"{Property("ControlType")} '{Property("Name")}' #{Property("AutomationId")} ({Property("ClassName")}){under}";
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

    [GeneratedRegex(@"^(LibreDevOps|System|MS|CommunityToolkit)\.[\w.`+]+$", RegexOptions.CultureInvariant)]
    private static partial Regex TypeName();

    // What a record says of itself when nothing better is given: "Shortcut { Keys = ... }".
    [GeneratedRegex(@"^[A-Z]\w* \{ \w+ = ", RegexOptions.CultureInvariant)]
    private static partial Regex RecordText();

    private static bool InScrollBar(AutomationElement control)
    {
        AutomationElement? parent = TreeWalker.ControlViewWalker.GetParent(control);
        return parent is not null && parent.Current.ControlType == ControlType.ScrollBar;
    }
}
