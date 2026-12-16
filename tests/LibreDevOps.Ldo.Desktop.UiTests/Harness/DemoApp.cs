using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using Condition = System.Windows.Automation.Condition;

namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>
/// The published app, started over the demo on its own home and driven through UI Automation. It
/// starts only on a CI runner, as it shows a window and takes the mouse and the keyboard, and
/// fails a test at the first step after which the app has stopped or said it failed.
/// </summary>
internal sealed class DemoApp : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

    private readonly Process process;
    private readonly string home;
    private readonly StringBuilder said = new();
    private readonly Lock saying = new();

    private DemoApp(Process process, string home)
    {
        this.process = process;
        this.home = home;
        process.ErrorDataReceived += (_, line) =>
        {
            lock (saying)
            {
                _ = said.AppendLine(line.Data);
            }
        };
        process.BeginErrorReadLine();
    }

    /// <summary>The app's main window.</summary>
    public AutomationElement Window { get; private set; } = null!;

    private string Said
    {
        get
        {
            lock (saying)
            {
                return said.ToString();
            }
        }
    }

    /// <summary>Starts the demo, waits for its window and fills the screen with it.</summary>
    public static DemoApp Start()
    {
        string? path = Environment.GetEnvironmentVariable("LDO_UI_APP");
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI")) || string.IsNullOrEmpty(path))
        {
            Assert.Inconclusive("The UI tests start the app and take the mouse and the keyboard: they run on a CI runner only, with LDO_UI_APP naming the app.");
        }

        string home = Path.Join(Path.GetTempPath(), $"ldo-ui-{Guid.NewGuid():N}");
        ProcessStartInfo start = new(path, "--demo") { UseShellExecute = false, RedirectStandardError = true };
        start.Environment["LDO_DOTNET_HOME"] = home;
        Process process = Process.Start(start) ?? throw new InvalidOperationException("The app did not start.");
        DemoApp app = new(process, home);
        app.Window = app.Wait(() => app.Windows().FirstOrDefault(), "the app's window");
        if (app.Window.TryGetCurrentPattern(WindowPattern.Pattern, out object pattern))
        {
            ((WindowPattern)pattern).SetWindowVisualState(WindowVisualState.Maximized);
        }

        app.Window.SetFocus();
        _ = app.Find(Id("Rail"), "the rail");
        return app;
    }

    public static Condition Id(string id) => new PropertyCondition(AutomationElement.AutomationIdProperty, id);

    public static Condition Named(string name) => new PropertyCondition(AutomationElement.NameProperty, name);

    public static Condition Of(ControlType type) => new PropertyCondition(AutomationElement.ControlTypeProperty, type);

    public static Condition All(params Condition[] conditions) => new AndCondition(conditions);

    /// <summary>The middle of an element on the screen.</summary>
    public static Point Centre(AutomationElement element)
    {
        Rect bounds = element.Current.BoundingRectangle;
        return new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
    }

    /// <summary>The first element to match, in any of the app's windows (a menu is a window of its own), once there is one.</summary>
    public AutomationElement Find(Condition condition, string what) =>
        Wait(() => Windows().Select(window => window.FindFirst(TreeScope.Descendants, condition)).FirstOrDefault(found => found is not null), what);

    /// <summary>Every element that matches now, in the order drawn.</summary>
    public List<AutomationElement> FindAll(Condition condition) =>
        [.. Windows().SelectMany(window => window.FindAll(TreeScope.Descendants, condition).Cast<AutomationElement>())];

    /// <summary>A line of the rail: a page or runbook (RailPage) or a group or folder (RailGroup).</summary>
    public AutomationElement Line(string id, string name) => Find(All(Id(id), Named(name)), $"the rail line '{name}'");

    /// <summary>The names of the rail's lines of a kind, in order.</summary>
    public List<string> Names(string id) => [.. FindAll(Id(id)).Select(line => line.Current.Name).Distinct()];

    /// <summary>
    /// Scrolls whatever holds an element until all of it is in sight, as a person would before
    /// pointing at it: the runner's screen is small, and the rail longer than it.
    /// </summary>
    public AutomationElement InSight(AutomationElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        AssertRunning($"bringing {element.Current.Name} into sight");
        if (Scroller(element) is not { } scroller)
        {
            return element;
        }

        ScrollPattern scroll = (ScrollPattern)scroller.GetCurrentPattern(ScrollPattern.Pattern);
        for (int tries = 0; tries < 100; tries++)
        {
            Rect view = scroller.Current.BoundingRectangle;
            Rect bounds = element.Current.BoundingRectangle;
            if (bounds.Top >= view.Top && bounds.Bottom <= view.Bottom)
            {
                return element;
            }

            scroll.ScrollVertical(bounds.Top < view.Top ? ScrollAmount.SmallDecrement : ScrollAmount.SmallIncrement);
            Thread.Sleep(50);
        }

        Assert.Fail($"{Line(element)} could not be scrolled into sight.");
        return element;
    }

    /// <summary>Presses an element as UI Automation does, then checks the app is still running.</summary>
    public void Invoke(AutomationElement element, string step)
    {
        ((InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        Thread.Sleep(400);
        AssertRunning(step);
    }

    /// <summary>Opens a line's right-click menu from the keyboard, as Shift+F10 does, and chooses an item.</summary>
    public void Menu(AutomationElement line, string item)
    {
        line.SetFocus();
        Input.Press(Input.Shift, Input.F10);
        Invoke(Find(All(Of(ControlType.MenuItem), Named(item)), $"the menu item '{item}'"), item);
    }

    /// <summary>Waits for the element with an automation id to have the keyboard, as a person would type into it.</summary>
    public AutomationElement WaitForKeyboard(string id) =>
        Wait(
            () => AutomationElement.FocusedElement is { } focused && focused.Current.ProcessId == process.Id && focused.Current.AutomationId == id ? focused : null,
            $"{id} with the keyboard");

    /// <summary>Waits for something to be so.</summary>
    public void WaitUntil(Func<bool> done, string what) => _ = Wait(() => done() ? what : null, what);

    /// <summary>Fails the test if the app has stopped or said it failed.</summary>
    public void AssertRunning(string step)
    {
        if (process.HasExited)
        {
            Assert.Fail($"The app stopped, with exit code {process.ExitCode}, at: {step}{Environment.NewLine}{Said}");
        }

        if (Said.Contains("Unhandled exception", StringComparison.Ordinal))
        {
            Assert.Fail($"The app said it failed, at: {step}{Environment.NewLine}{Said}");
        }
    }

    /// <summary>What is on the screen, for a test that failed: each element's type, name, id and status, then what the app said.</summary>
    public string Describe()
    {
        StringBuilder text = new();
        _ = text.AppendLine(AutomationElement.FocusedElement is { } focused ? $"The keyboard is with {Line(focused)}" : "Nothing has the keyboard.");
        foreach (AutomationElement window in Windows())
        {
            Walk(window, 0, text);
        }

        return text.AppendLine("The app said:").Append(Said).ToString();
    }

    /// <summary>Stops the app if it is still running, and removes its home.</summary>
    public void Dispose()
    {
        if (!process.HasExited)
        {
            process.Kill(entireProcessTree: true);
            _ = process.WaitForExit(5000);
        }

        process.Dispose();
        if (Directory.Exists(home))
        {
            Directory.Delete(home, recursive: true);
        }
    }

    private static string Line(AutomationElement element)
    {
        AutomationElement.AutomationElementInformation about = element.Current;
        return $"{about.ControlType.ProgrammaticName} '{about.Name}' #{about.AutomationId} [{about.ItemStatus}]";
    }

    private static void Walk(AutomationElement element, int depth, StringBuilder text)
    {
        if (text.Length > 200_000)
        {
            return;
        }

        _ = text.Append(' ', depth * 2).AppendLine(Line(element));
        for (AutomationElement? child = TreeWalker.ControlViewWalker.GetFirstChild(element); child is not null; child = TreeWalker.ControlViewWalker.GetNextSibling(child))
        {
            Walk(child, depth + 1, text);
        }
    }

    private static AutomationElement? Scroller(AutomationElement element)
    {
        for (AutomationElement? up = TreeWalker.ControlViewWalker.GetParent(element); up is not null && up != AutomationElement.RootElement; up = TreeWalker.ControlViewWalker.GetParent(up))
        {
            if (up.TryGetCurrentPattern(ScrollPattern.Pattern, out object pattern) && ((ScrollPattern)pattern).Current.VerticallyScrollable)
            {
                return up;
            }
        }

        return null;
    }

    private IEnumerable<AutomationElement> Windows() =>
        AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id)).Cast<AutomationElement>();

    private T Wait<T>(Func<T?> find, string what)
        where T : class
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (true)
        {
            AssertRunning($"waiting for {what}");
            try
            {
                if (find() is { } found)
                {
                    return found;
                }
            }
            catch (ElementNotAvailableException)
            {
                // A line remade while it was read: look again.
            }

            if (watch.Elapsed > Patience)
            {
                Assert.Fail($"There is no {what} after {Patience.TotalSeconds} seconds.");
            }

            Thread.Sleep(200);
        }
    }
}
