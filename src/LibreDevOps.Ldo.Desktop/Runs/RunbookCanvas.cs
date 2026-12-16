using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Desktop.Runs;

/// <summary>
/// Lays a runbook's steps out as a diagram: one column for each stage, the steps of a stage one
/// above the other, and a line from each step to every step that needs it.
/// </summary>
public sealed class RunbookCanvas : Panel
{
    /// <summary>The property behind <see cref="Pulse" />.</summary>
    public static readonly DependencyProperty PulseProperty = DependencyProperty.Register(
        nameof(Pulse), typeof(int), typeof(RunbookCanvas), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    private const double NodeWidth = 206;
    private const double NodeHeight = 64;
    private const double StageGap = 44;
    private const double LaneGap = 12;

    /// <summary>A number that changes whenever a step does: the lines are drawn again, in the colours of the new states.</summary>
    public int Pulse
    {
        get => (int)GetValue(PulseProperty);
        set => SetValue(PulseProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        int stages = 0;
        int lanes = 0;
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(NodeWidth, NodeHeight));
            if (StepOf(child) is RunbookStepViewModel step)
            {
                stages = Math.Max(stages, step.Stage + 1);
                lanes = Math.Max(lanes, step.LanesInStage);
            }
        }

        double width = (stages * NodeWidth) + ((stages - 1) * StageGap);
        double height = (lanes * NodeHeight) + ((lanes - 1) * LaneGap);
        return new Size(Math.Max(0, width), Math.Max(0, height));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in InternalChildren)
        {
            if (StepOf(child) is RunbookStepViewModel step)
            {
                child.Arrange(Slot(step, finalSize.Height));
            }
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        Dictionary<string, RunbookStepViewModel> steps = [];
        foreach (UIElement child in InternalChildren)
        {
            if (StepOf(child) is RunbookStepViewModel step)
            {
                steps[step.Id] = step;
            }
        }

        foreach (RunbookStepViewModel to in steps.Values)
        {
            foreach (string id in to.DependsOn)
            {
                if (steps.TryGetValue(id, out RunbookStepViewModel? from))
                {
                    DrawLine(dc, from, to);
                }
            }
        }
    }

    private static RunbookStepViewModel? StepOf(UIElement child) => (child as FrameworkElement)?.DataContext as RunbookStepViewModel;

    // A column's steps sit round the middle of the diagram, so a lone step lines up with the
    // middle one of three.
    private static Rect Slot(RunbookStepViewModel step, double height)
    {
        double block = (step.LanesInStage * NodeHeight) + ((step.LanesInStage - 1) * LaneGap);
        double top = ((height - block) / 2) + (step.Lane * (NodeHeight + LaneGap));
        return new Rect(step.Stage * (NodeWidth + StageGap), top, NodeWidth, NodeHeight);
    }

    private void DrawLine(DrawingContext dc, RunbookStepViewModel from, RunbookStepViewModel to)
    {
        Rect source = Slot(from, RenderSize.Height);
        Rect target = Slot(to, RenderSize.Height);
        Point start = new(source.Right, source.Top + (source.Height / 2));
        Point end = new(target.Left, target.Top + (target.Height / 2));
        double bend = (end.X - start.X) / 2;
        Brush colour = ColourOf(from.State);

        StreamGeometry line = new();
        using (StreamGeometryContext context = line.Open())
        {
            context.BeginFigure(start, isFilled: false, isClosed: false);
            context.BezierTo(new Point(start.X + bend, start.Y), new Point(end.X - bend, end.Y), new Point(end.X - 6, end.Y), isStroked: true, isSmoothJoin: true);
        }

        StreamGeometry head = new();
        using (StreamGeometryContext context = head.Open())
        {
            context.BeginFigure(end, isFilled: true, isClosed: true);
            context.LineTo(new Point(end.X - 7, end.Y - 4), isStroked: false, isSmoothJoin: false);
            context.LineTo(new Point(end.X - 7, end.Y + 4), isStroked: false, isSmoothJoin: false);
        }

        dc.DrawGeometry(null, new Pen(colour, 1.5), line);
        dc.DrawGeometry(colour, null, head);
    }

    // A line takes the colour of the step it leaves: green once that step has done its part.
    private Brush ColourOf(StepState state)
    {
        string key = state switch
        {
            StepState.Succeeded => "Success.Text",
            StepState.Failed or StepState.Skipped => "Border.Default",
            StepState.Waiting or StepState.Running => "Border.Strong",
            _ => "Border.Strong",
        };
        return TryFindResource(key) as Brush ?? Brushes.Gray;
    }
}
