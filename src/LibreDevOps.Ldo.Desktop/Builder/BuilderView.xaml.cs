using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.Desktop.Parts;

namespace LibreDevOps.Ldo.Desktop.Builder;

/// <summary>
/// The My runbooks page. The view model does the work; this only turns the mouse into it: a step
/// kind dragged from the right, or a step's grip dragged, says where it would go and goes there,
/// and a step's box pressed in the workflow brings its card into sight.
/// </summary>
public sealed partial class BuilderView : UserControl
{
    private const string Format = "ldo-dotnet/step";

    /// <summary>
    /// Below this width the page is narrow, as in a window snapped to half a 1920 screen: the
    /// person's runbooks go above the runbook, in a row that wraps, to give it room.
    /// </summary>
    public const double NarrowBelow = 1000;

    /// <summary>
    /// Below this height the page is short, as on a laptop's screen or a window not maximised: the
    /// workflow is put away, so the runbook's steps and the steps to add keep their room. Each
    /// step's card says its number, and what it runs only if, as the workflow would.
    /// </summary>
    public const double ShortBelow = 700;

    /// <summary>The most of the page's height the workflow takes: past it, the workflow scrolls.</summary>
    public const double WorkflowShare = 0.35;

    /// <summary>Whether the page is narrow.</summary>
    public static readonly DependencyProperty IsNarrowProperty = DependencyProperty.Register(nameof(IsNarrow), typeof(bool), typeof(BuilderView));

    /// <summary>Whether the page is short.</summary>
    public static readonly DependencyProperty IsShortProperty = DependencyProperty.Register(nameof(IsShort), typeof(bool), typeof(BuilderView));

    private readonly DragStart drag = new();

    /// <summary>Makes the view.</summary>
    public BuilderView()
    {
        InitializeComponent();
        SizeChanged += (_, e) =>
        {
            IsNarrow = e.NewSize.Width < NarrowBelow;
            IsShort = e.NewSize.Height < ShortBelow;
            Workflow.MaxHeight = e.NewSize.Height * WorkflowShare;
        };
    }

    /// <summary>Gets whether the page is narrow, which the layout follows.</summary>
    public bool IsNarrow
    {
        get => (bool)GetValue(IsNarrowProperty);
        private set => SetValue(IsNarrowProperty, value);
    }

    /// <summary>Gets whether the page is short, which puts the workflow away.</summary>
    public bool IsShort
    {
        get => (bool)GetValue(IsShortProperty);
        private set => SetValue(IsShortProperty, value);
    }

    private BuilderPageViewModel? Page => DataContext as BuilderPageViewModel;

    private void OnBlockDown(object sender, MouseButtonEventArgs e) => Press(e);

    private void OnBlockMove(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: StepBlock block } source)
        {
            Drag(source, block, DragDropEffects.Copy, e);
        }
    }

    // A block chosen rather than dragged goes after the step chosen, or at the end.
    private void OnBlockClick(object sender, RoutedEventArgs e)
    {
        if (!drag.Dragged && sender is FrameworkElement { DataContext: StepBlock block })
        {
            Page?.AddCommand.Execute(block);
        }
    }

    // A step's box pressed in the workflow opens its card (the box's command); once the cards have
    // been laid out again, the top of that card is scrolled into sight.
    private void OnWorkflowStepClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: BuilderStepViewModel step })
        {
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => ShowCard(step));
        }
    }

    // What keeps the runbook from being saved, or what Save will change, is read out as it changes:
    // a screen reader on the name box would not hear it otherwise. An element with no automation
    // peer cannot be read out, and is left alone.
    private void OnSaid(object sender, DataTransferEventArgs e)
    {
        if (sender is TextBlock { Text.Length: > 0 } said && UIElementAutomationPeer.CreatePeerForElement(said) is { } peer)
        {
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }

    // The question about changes not saved is brought into sight, with the keyboard on Save (or
    // Cancel, while the runbook can't be saved), wherever the page was scrolled to: it is asked as
    // the window closes, too, from wherever the person was.
    private void OnUnsavedAsked(object sender, DataTransferEventArgs e)
    {
        if (sender is TextBlock { Text.Length: > 0 })
        {
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
            {
                Unsaved.BringIntoView();
                _ = (UnsavedSave.IsEnabled ? UnsavedSave : UnsavedCancel).Focus();
            });
        }
    }

    // A card's Add input, as Read incident's: the form to add one opens above the steps, with the
    // kind the card needs chosen, so it is brought into sight with the keyboard on its name.
    private void OnAskForInput(object sender, RoutedEventArgs e) => _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
    {
        AskForm.BringIntoView();
        _ = AskName.Focus();
    });

    private void ShowCard(BuilderStepViewModel step)
    {
        if (StepList.ItemContainerGenerator.ContainerFromItem(step) is FrameworkElement card)
        {
            card.BringIntoView(new Rect(0, 0, card.ActualWidth, Math.Min(card.ActualHeight, Editor.ViewportHeight)));
        }
    }

    // Undo and a runbook to start from go once pressed: the keyboard goes to the step put back, or
    // to the first step of the runbook started, rather than nowhere.
    private void OnUndoClick(object sender, RoutedEventArgs e) => AfterLayout(() => Page?.Selected);

    private void OnStartClick(object sender, RoutedEventArgs e) => AfterLayout(() => Page?.Steps.FirstOrDefault());

    private void AfterLayout(Func<BuilderStepViewModel?> step) => _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
    {
        if (step() is { } shown && StepList.ItemContainerGenerator.ContainerFromItem(shown) is FrameworkElement card)
        {
            ShowCard(shown);
            _ = FindHeading(card)?.Focus();
        }
    });

    // A card's heading, which opens and closes it: the first thing on the card the keyboard stops on.
    private static ToggleButton? FindHeading(DependencyObject under)
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(under); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(under, index);
            if (child is ToggleButton heading && AutomationProperties.GetAutomationId(heading) == "BuilderStepHeader")
            {
                return heading;
            }

            if (FindHeading(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private void OnGripDown(object sender, MouseButtonEventArgs e) => Press(e);

    private void OnGripMove(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: BuilderStepViewModel step } source)
        {
            Drag(source, step, DragDropEffects.Move, e);
        }
    }

    private void OnFlowDragOver(object sender, DragEventArgs e)
    {
        object? carried = e.Data.GetData(Format);
        e.Effects = carried switch
        {
            StepBlock => DragDropEffects.Copy,
            BuilderStepViewModel => DragDropEffects.Move,
            _ => DragDropEffects.None,
        };
        Page?.ShowDrop(carried is null ? null : PlaceUnder(e));
        e.Handled = true;
    }

    private void OnFlowDragLeave(object sender, DragEventArgs e)
    {
        // Leaving a card for the flow round it is not leaving the flow.
        if (!Flow.IsMouseOver)
        {
            Page?.ShowDrop(null);
        }
    }

    private void OnFlowDrop(object sender, DragEventArgs e)
    {
        Page?.Drop(e.Data.GetData(Format), PlaceUnder(e));
        e.Handled = true;
    }

    private void Press(MouseButtonEventArgs e) => drag.Press(this, e);

    private void Drag(FrameworkElement source, object carried, DragDropEffects effect, MouseEventArgs e)
    {
        if (drag.TryStart(source, this, e, Format, carried, effect))
        {
            Page?.ShowDrop(null);
        }
    }

    // The place before the first card whose middle is below the mouse.
    private int PlaceUnder(DragEventArgs e)
    {
        double down = e.GetPosition(StepList).Y;
        List<double> middles = [];
        for (int index = 0; index < StepList.Items.Count; index++)
        {
            if (StepList.ItemContainerGenerator.ContainerFromIndex(index) is FrameworkElement card)
            {
                middles.Add(card.TranslatePoint(new Point(0, 0), StepList).Y + (card.ActualHeight / 2));
            }
        }

        return DropPlace.Index(middles, down);
    }
}
