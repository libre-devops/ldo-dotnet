using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using Condition = System.Windows.Automation.Condition;

namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>
/// The app, started over the demo on its own home and driven through UI Automation, the mouse and
/// the keyboard. It shows a window and takes the mouse and the keyboard, so it starts only on a CI
/// runner, or where LDO_UI_RUN asks for it; and it sends no key while another program has the
/// keyboard, and no click where another program's window is, so a person's own Windows is safe if
/// they click away: the test stops instead. A test fails at the first step after which the app has
/// stopped or said it failed.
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

    /// <summary>The app's process, for tools that look at it whole.</summary>
    public int ProcessId => process.Id;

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
        bool asked = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI")) || Environment.GetEnvironmentVariable("LDO_UI_RUN") == "1";
        if (!asked || string.IsNullOrEmpty(path))
        {
            Assert.Inconclusive("The UI tests start the app and take the mouse and the keyboard: they run on a CI runner, or with LDO_UI_RUN=1 (just ui-test), with LDO_UI_APP naming the app.");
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

    /// <summary>Takes the window out of maximised and sizes it, as a smaller screen would have it.</summary>
    public void Size(double width, double height)
    {
        if (Window.TryGetCurrentPattern(WindowPattern.Pattern, out object window))
        {
            ((WindowPattern)window).SetWindowVisualState(WindowVisualState.Normal);
        }

        if (Window.TryGetCurrentPattern(TransformPattern.Pattern, out object transform))
        {
            ((TransformPattern)transform).Resize(width, height);
        }

        Thread.Sleep(400);
        AssertRunning($"sizing the window to {width} by {height}");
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

    /// <summary>The first element to match inside another, once there is one.</summary>
    public AutomationElement FindIn(AutomationElement within, Condition condition, string what)
    {
        ArgumentNullException.ThrowIfNull(within);
        return Wait(() => within.FindFirst(TreeScope.Descendants, condition), what);
    }

    /// <summary>Every element that matches now, in the order drawn.</summary>
    public List<AutomationElement> FindAll(Condition condition) =>
        [.. Windows().SelectMany(window => window.FindAll(TreeScope.Descendants, condition).Cast<AutomationElement>())];

    /// <summary>A line of the rail: a page or runbook (RailPage) or a group or folder (RailGroup).</summary>
    public AutomationElement Line(string id, string name) => Find(All(Id(id), Named(name)), $"the rail line '{name}'");

    /// <summary>The names of the rail's lines of a kind, in order.</summary>
    public List<string> Names(string id) => [.. FindAll(Id(id)).Select(line => line.Current.Name).Distinct()];

    /// <summary>
    /// Scrolls whatever holds an element until all of it is in sight, as a person would before
    /// pointing at it: the runner's screen is small, and the rail longer than it. A panel that
    /// scrolls inside a page that scrolls is scrolled first, then the page: a scroller's bounds are
    /// its whole size, in sight or not, so an element inside the panel's bounds can still be below
    /// the screen.
    /// </summary>
    public AutomationElement InSight(AutomationElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        AssertRunning($"bringing {element.Current.Name} into sight");
        foreach (AutomationElement scroller in Scrollers(element))
        {
            Assert.IsTrue(ScrolledTo(element, scroller), $"{Line(element)} could not be scrolled into sight.");
        }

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
        ArgumentNullException.ThrowIfNull(line);
        line.SetFocus();
        Keys("+{F10}", $"opening the menu of {line.Current.Name}");
        Invoke(Find(All(Of(ControlType.MenuItem), Named(item)), $"the menu item '{item}'"), item);
    }

    /// <summary>Presses keys, as Windows Forms writes them ("^k" is Ctrl+K), once the app has the keyboard.</summary>
    public void Keys(string keys, string step)
    {
        HasKeyboard(step);
        Input.Keys(keys);
        AssertRunning(step);
    }

    /// <summary>Types text, once the app has the keyboard.</summary>
    public void Type(string text, string step)
    {
        HasKeyboard(step);
        Input.Type(text);
        AssertRunning(step);
    }

    /// <summary>Clicks a point, once the app has the keyboard and its window is under the point.</summary>
    public void Click(Point at, string step)
    {
        HasKeyboard(step);
        IsOver(at, step);
        Input.Click(at);
        AssertRunning(step);
    }

    /// <summary>Presses the button of a name with the mouse, as a person does, once it is in sight.</summary>
    public void Press(string name)
    {
        AutomationElement button = InSight(Find(All(Of(ControlType.Button), Named(name)), $"the button '{name}'"));
        button.SetFocus();
        Click(Centre(button), $"pressing {name}");
    }

    /// <summary>Chooses the radio button of a name with the mouse, as a person does, once it is in sight, and waits until it shows chosen.</summary>
    public void Choose(string name)
    {
        AutomationElement choice = InSight(Find(All(Of(ControlType.RadioButton), Named(name)), $"the choice '{name}'"));
        choice.SetFocus();
        Click(Centre(choice), $"choosing {name}");
        WaitUntil(() => choice.TryGetCurrentPattern(SelectionItemPattern.Pattern, out object pattern) && ((SelectionItemPattern)pattern).Current.IsSelected, $"{name} chosen");
    }

    /// <summary>Ticks the box of a name with the mouse and waits until it shows ticked.</summary>
    public void Tick(string name)
    {
        AutomationElement tick = InSight(Find(All(Of(ControlType.CheckBox), Named(name)), $"the tick '{name}'"));
        Click(Centre(tick), $"ticking {name}");
        WaitUntil(() => tick.GetCurrentPattern(TogglePattern.Pattern) is TogglePattern toggle && toggle.Current.ToggleState == ToggleState.On, $"{name} ticked");
    }

    /// <summary>Drags from one point to another, both over the app's window, once it has the keyboard.</summary>
    public void Drag(Point from, Point to, string step)
    {
        HasKeyboard(step);
        IsOver(from, step);
        IsOver(to, step);
        Input.Drag(from, to);
        AssertRunning(step);
    }

    /// <summary>Saves a picture of the app's window, named for the moment.</summary>
    public string Picture(string name) => ScreenShot.Save(Window.Current.BoundingRectangle, name);

    /// <summary>How light an element's background is drawn on the screen: 0 for black, 1 for white.</summary>
    public double Lightness(AutomationElement element)
    {
        AssertRunning("measuring how light the window is");
        return ScreenShot.Lightness(element.Current.BoundingRectangle);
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

    // Nothing is typed while another program has the keyboard: on a person's own Windows, that is
    // them, working, and the test stops rather than type into their window.
    private void HasKeyboard(string step)
    {
        AssertRunning(step);
        if (AutomationElement.FocusedElement is not { } focused || focused.Current.ProcessId != process.Id)
        {
            Assert.Fail($"Another program has the keyboard, so nothing was sent, at: {step}");
        }
    }

    private void IsOver(Point at, string step)
    {
        if (AutomationElement.FromPoint(at).Current.ProcessId != process.Id)
        {
            Assert.Fail($"Another program's window is over the app at {at}, so nothing was clicked, at: {step}");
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

    // Every scroller round an element that can scroll up and down, the nearest first.
    private static List<AutomationElement> Scrollers(AutomationElement element)
    {
        List<AutomationElement> found = [];
        for (AutomationElement? up = TreeWalker.ControlViewWalker.GetParent(element); up is not null && up != AutomationElement.RootElement; up = TreeWalker.ControlViewWalker.GetParent(up))
        {
            if (up.TryGetCurrentPattern(ScrollPattern.Pattern, out object pattern) && ((ScrollPattern)pattern).Current.VerticallyScrollable)
            {
                found.Add(up);
            }
        }

        return found;
    }

    // Scrolls one scroller until all of the element is inside its bounds; false when it never is.
    // An element more than the scroller's height away is neared a page at a time, as a long list
    // of steps to add on the runner's small screen is further than a hundred lines.
    private static bool ScrolledTo(AutomationElement element, AutomationElement scroller)
    {
        ScrollPattern scroll = (ScrollPattern)scroller.GetCurrentPattern(ScrollPattern.Pattern);
        for (int tries = 0; tries < 100; tries++)
        {
            Rect view = scroller.Current.BoundingRectangle;
            Rect bounds = element.Current.BoundingRectangle;
            if (bounds.Top >= view.Top && bounds.Bottom <= view.Bottom)
            {
                return true;
            }

            bool up = bounds.Top < view.Top;
            bool far = (up ? view.Top - bounds.Top : bounds.Bottom - view.Bottom) > view.Height;
            scroll.ScrollVertical((up, far) switch
            {
                (true, true) => ScrollAmount.LargeDecrement,
                (true, false) => ScrollAmount.SmallDecrement,
                (false, true) => ScrollAmount.LargeIncrement,
                (false, false) => ScrollAmount.SmallIncrement,
            });
            Thread.Sleep(50);
        }

        return false;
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
