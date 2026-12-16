using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LibreDevOps.Ldo.App.Builder;

namespace LibreDevOps.Ldo.Desktop.Builder;

/// <summary>
/// The My runbooks page. The view model does the work; this only turns the mouse into it: a step
/// kind dragged from the right, or a step's grip dragged, says where it would go and goes there.
/// </summary>
public sealed partial class BuilderView : UserControl
{
    private const string Format = "ldo-dotnet/step";

    private Point pressed;
    private bool dragged;

    /// <summary>Makes the view.</summary>
    public BuilderView() => InitializeComponent();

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
        if (!dragged && sender is FrameworkElement { DataContext: StepBlock block })
        {
            Page?.AddCommand.Execute(block);
        }

        dragged = false;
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

    private void Press(MouseButtonEventArgs e)
    {
        pressed = e.GetPosition(this);
        dragged = false;
    }

    private void Drag(FrameworkElement source, object carried, DragDropEffects effect, MouseEventArgs e)
    {
        Vector moved = e.GetPosition(this) - pressed;
        if (e.LeftButton != MouseButtonState.Pressed
            || (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance))
        {
            return;
        }

        dragged = true;
        _ = DragDrop.DoDragDrop(source, new DataObject(Format, carried), effect);
        Page?.ShowDrop(null);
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
