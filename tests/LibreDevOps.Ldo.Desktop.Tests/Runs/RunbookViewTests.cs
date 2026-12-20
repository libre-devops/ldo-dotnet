using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Desktop.Parts;
using LibreDevOps.Ldo.Desktop.Runs;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests.Runs;

[TestClass]
public sealed class RunbookViewTests
{
    // The menu is never opened: that would put a window on the desktop. It is given the step as its
    // target and laid out, as WPF does on a right-click, and its bindings are checked.
    [TestMethod]
    public void Each_step_offers_turning_it_off_on_a_right_click_and_says_turn_back_on_once_off() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = new();
        using RunHistory history = new(null);
        RunbookPageViewModel page = new(FakeStep.Book(FakeStep.Passing("pim"), FakeStep.Passing("hunt", "pim")), new RunbookRunner(clock), clock, history);
        RunbookView view = new() { DataContext = page };
        view.Measure(new Size(1200, 800));
        view.Arrange(new Rect(0, 0, 1200, 800));
        view.UpdateLayout();

        Grid card = Descendants<Grid>(view).First(grid => grid.ContextMenu is not null && grid.DataContext is RunbookStepViewModel { Id: "pim" });
        ContextMenu menu = card.ContextMenu!;
        menu.PlacementTarget = card;
        menu.Measure(new Size(400, 300));
        menu.Arrange(new Rect(0, 0, 400, 300));
        menu.UpdateLayout();
        MenuItem item = menu.Items.OfType<MenuItem>().Single();

        Assert.IsFalse(menu.IsOpen);
        Assert.AreSame(page, menu.DataContext);
        Assert.AreSame(page.TurnCommand, item.Command);
        Assert.AreSame(page.Steps[0], item.CommandParameter);
        Assert.AreEqual("Disable on this device", item.Header);

        page.TurnCommand.Execute(page.Steps[0]);
        menu.UpdateLayout();
        Assert.AreEqual("Enable", item.Header);
    });

    // A step's table is drawn by the grid the Hunting page uses. A cell's menu copies its value and,
    // for a row the step gave a page, opens that page or copies its address: the step's, never the
    // cell's text.
    [TestMethod]
    public void A_steps_table_is_the_shared_grid_and_a_cells_menu_opens_the_rows_page_never_its_text() => UiThreadHost.Run(() =>
    {
        Opener opener = new();
        using RunHistory history = new(null);
        RunbookPageViewModel page = Ran(opener, Incidents(), history);
        RunbookView view = Laid(page);
        TextBlock cell = Descendants<TextBlock>(view).First(block => block.DataContext is ResultCell { Text: "https://evil.example/" });
        ContextMenu menu = cell.ContextMenu!;
        menu.PlacementTarget = cell;
        menu.Measure(new Size(400, 300));
        menu.Arrange(new Rect(0, 0, 400, 300));
        menu.UpdateLayout();
        MenuItem[] items = [.. menu.Items.OfType<MenuItem>()];

        Assert.HasCount(1, Descendants<ResultGrid>(view));
        Assert.IsFalse(menu.IsOpen);
        Assert.AreSame(page, menu.DataContext);
        Assert.AreEqual("Open in Defender|Copy link|Copy value", string.Join('|', items.Select(item => item.Header)));
        Assert.AreEqual("Open in Defender (opens in browser)", AutomationProperties.GetName(items[0]));
        Assert.AreEqual((page.OpenRowCommand, page.CopyRowLinkCommand, page.CopyValueCommand), (items[0].Command, items[1].Command, items[2].Command));
        Assert.IsTrue(items.All(item => item.Visibility == Visibility.Visible));
        Assert.IsTrue(items.All(item => ReferenceEquals(item.CommandParameter, cell.DataContext)));

        items[0].Command.Execute(items[0].CommandParameter);
        Assert.AreEqual(IncidentPage, opener.Opened.Single());
    });

    // A row is chosen by a click on one of its cells or the keyboard's focus on it: the button over
    // the table opens it, and so does Enter on any of its cells. A row with no page opens nothing.
    [TestMethod]
    public void The_button_over_the_table_opens_the_row_chosen_and_enter_on_a_cell_opens_its_row() => UiThreadHost.Run(() =>
    {
        Opener opener = new();
        using RunHistory history = new(null);
        RunbookPageViewModel page = Ran(opener, Incidents(), history);
        RunbookView view = Laid(page);
        Button open = Descendants<Button>(view).Single(button => AutomationProperties.GetAutomationId(button) == "RunOpenRow");
        ResultGrid grid = Descendants<ResultGrid>(view).Single();
        ResultGridViewModel table = page.SelectedStep.Grid!;
        Assert.AreEqual((Visibility.Visible, false), (open.Visibility, open.IsEnabled), "No row is chosen yet.");

        // A press on a cell asks for the focus. Off screen only the logical focus can be given, so
        // the keyboard's focus that follows on screen, which chooses the row, is raised here.
        TextBlock cell = Descendants<TextBlock>(view).First(block => ReferenceEquals(block.DataContext, table.Rows[0].Cells[2]));
        DependencyObject scope = FocusManager.GetFocusScope(cell);
        FocusManager.SetFocusedElement(scope, null);
        cell.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right) { RoutedEvent = UIElement.PreviewMouseDownEvent });
        Assert.AreSame(cell, FocusManager.GetFocusedElement(scope));
        cell.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, null, cell) { RoutedEvent = Keyboard.GotKeyboardFocusEvent });
        view.UpdateLayout();
        Assert.AreSame(table.Rows[0].Cells[2], table.Chosen);
        Assert.IsTrue(open.IsEnabled);
        Assert.IsTrue(cell.Focusable);
        Assert.AreEqual(("Open in Defender", "Open in Defender (opens in browser)"), (open.Content, AutomationProperties.GetName(open)));
        open.Command.Execute(open.CommandParameter);
        Assert.IsTrue(grid.Open(table.Rows[0].Cells[0]));
        Assert.IsFalse(grid.Open(table.Rows[1].Cells[0]), "A row the step gave no page.");
        Assert.IsFalse(grid.Open(null));

        Assert.AreEqual(2, opener.Opened.Count);
        Assert.IsTrue(opener.Opened.All(link => link == IncidentPage));
    });

    // A fact that leads to a page, such as the issue a step raised, is a button named for it that
    // says it opens the browser, with the link to copy on its menu; a plain value can be selected
    // and copied, and is named for its label.
    [TestMethod]
    public void A_fact_that_leads_to_a_page_is_a_button_that_opens_it_and_a_plain_value_can_be_selected() => UiThreadHost.Run(() =>
    {
        Opener opener = new();
        Uri issue = new("https://contoso.atlassian.net/browse/OPS-123");
        FakeStep raised = new("raise", [], (_, _) => Task.FromResult(new StepOutcome(
            Said.With(),
            [new StepFact(IssueLabel.With(), "OPS-123"), new StepFact(LinkLabel.With(), issue.AbsoluteUri) { Link = issue, LinkName = "OPS-123" }])));
        using RunHistory history = new(null);
        RunbookPageViewModel page = Ran(opener, raised, history);
        RunbookView view = Laid(page);
        Button link = Descendants<Button>(view).Single(button => button.DataContext is StepFactViewModel { HasLink: true });
        TextBox plain = Descendants<TextBox>(view).Single(box => box.DataContext is StepFactViewModel { Value: "OPS-123" });

        Assert.AreEqual(("Open OPS-123", "Open OPS-123 (opens in browser)", Visibility.Visible), (((TextBlock)link.Content).Text, AutomationProperties.GetName(link), link.Visibility));
        Assert.AreEqual((Visibility.Visible, true, "issue"), (plain.Visibility, plain.IsReadOnly, AutomationProperties.GetName(plain)));
        Assert.AreSame(page.OpenFactCommand, link.Command);
        link.Command.Execute(link.CommandParameter);
        Assert.AreEqual(issue, opener.Opened.Single());

        ContextMenu menu = link.ContextMenu!;
        menu.PlacementTarget = link;
        menu.Measure(new Size(400, 300));
        menu.Arrange(new Rect(0, 0, 400, 300));
        menu.UpdateLayout();
        MenuItem copy = menu.Items.OfType<MenuItem>().Single();
        Assert.AreEqual(("Copy link", page.CopyFactLinkCommand), (copy.Header, copy.Command));
        Assert.AreSame(link.DataContext, copy.CommandParameter);
    });

    // The page is narrow for its text below a width that grows with the text size. There the runs
    // kept go under the step's panel, which then has the page's width; on a wider page, beside it.
    [TestMethod]
    public void The_runs_kept_go_under_the_steps_panel_where_the_page_is_narrow_for_its_text() => UiThreadHost.Run(() =>
    {
        using RunHistory history = new(null);
        RunbookPageViewModel page = Ran(new Opener(), Incidents(), history);
        RunbookView view = Laid(page);
        FrameworkElement chosen = (FrameworkElement)view.FindName("Chosen");
        FrameworkElement kept = (FrameworkElement)view.FindName("Kept");

        Assert.IsFalse(view.IsNarrow);
        Assert.AreEqual(Bounds(chosen, view).Top, Bounds(kept, view).Top, 1, "Beside the step's panel.");
        Assert.IsGreaterThan(Bounds(chosen, view).Right, Bounds(kept, view).Left);

        Lay(view, RunbookView.NarrowBelow - 100);
        Assert.IsTrue(view.IsNarrow);
        Assert.IsGreaterThanOrEqualTo(Bounds(chosen, view).Bottom, Bounds(kept, view).Top, "Under the step's panel.");
        Assert.AreEqual(Bounds(chosen, view).Width, Bounds(kept, view).Width, 1, "As wide as the step's panel.");

        // At 150% a page of 1200 is narrow for its text, and one of 1600 isn't.
        view.Resources["Text.Scale"] = 1.5;
        Lay(view, 1200);
        Assert.IsTrue(view.IsNarrow);
        Lay(view, 1600);
        Assert.IsFalse(view.IsNarrow);
        Assert.AreEqual(Bounds(chosen, view).Top, Bounds(kept, view).Top, 1, "Beside the step's panel again.");
    });

    private static readonly TextEntry Said = new("test.view.said", "Done.");
    private static readonly TextEntry IssueLabel = new("test.view.issue", "issue", kind: TextKind.Label);
    private static readonly TextEntry LinkLabel = new("test.view.link", "link", kind: TextKind.Label);
    private static readonly TextEntry Portal = new("test.view.portal", "Defender", kind: TextKind.Label);
    private static readonly Uri IncidentPage = new("https://security.microsoft.com/incidents/7?tid=00000000-0000-0000-0000-000000000001");

    // Two incidents: the first with its page in the portal and a cell holding an address of its own,
    // the second with no page.
    private static FakeStep Incidents() => new("incidents", [], (_, _) => Task.FromResult(new StepOutcome(
        Said.With(),
        [],
        new StepTable(["Id", "Title", "Url"], [["7", "Sign-in from an unfamiliar place", "https://evil.example/"], ["8", "Unusual file download", "https://contoso.example/"]])
        {
            Links = [IncidentPage, null],
            LinksTo = Portal.With(),
        })));

    private static RunbookPageViewModel Ran(Opener opener, FakeStep step, RunHistory history)
    {
        FakeTimeProvider clock = new();
        RunbookPageViewModel page = new(FakeStep.Book(step), new RunbookRunner(clock), clock, history);
        page.Connect(_ => true, opener: opener);
        page.RunCommand.Execute(null);
        UiThreadHost.Until(() => page.HasRun && !page.IsRunning);
        return page;
    }

    private static RunbookView Laid(RunbookPageViewModel page)
    {
        RunbookView view = new() { DataContext = page };
        view.Measure(new Size(1200, 1000));
        view.Arrange(new Rect(0, 0, 1200, 1000));
        view.UpdateLayout();
        return view;
    }

    // Laid out again at another width: a page that turns narrow, or wide, lays itself out once more.
    private static void Lay(RunbookView view, double width)
    {
        view.Measure(new Size(width, 1000));
        view.Arrange(new Rect(0, 0, width, 1000));
        view.UpdateLayout();
        view.UpdateLayout();
    }

    private static Rect Bounds(FrameworkElement element, Visual within) =>
        element.TransformToAncestor(within).TransformBounds(new Rect(element.RenderSize));

    private static IEnumerable<T> Descendants<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is T found)
            {
                yield return found;
            }

            foreach (T deeper in Descendants<T>(child))
            {
                yield return deeper;
            }
        }
    }

    // Says what it was asked to open, and never opens anything.
    private sealed class Opener : ILinkOpener
    {
        public List<Uri> Opened { get; } = [];

        public bool Open(Uri address)
        {
            Opened.Add(address);
            return true;
        }
    }
}
