using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Desktop.Runs;

/// <summary>
/// Lays a runbook's steps out as a diagram: one column for each stage, the steps of a stage one
/// above the other, and a line from each step to every step that needs it. A runbook's page and
/// the builder both draw with it: each child's data is an <see cref="IDiagramStep" />.
/// </summary>
public sealed class RunbookCanvas : Panel
{
    /// <summary>The property behind <see cref="Pulse" />.</summary>
    public static readonly DependencyProperty PulseProperty = DependencyProperty.Register(
        nameof(Pulse), typeof(int), typeof(RunbookCanvas), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The property behind <see cref="DoneColour" />.</summary>
    public static readonly DependencyProperty DoneColourProperty = Colour(nameof(DoneColour), Brushes.Green);

    /// <summary>The property behind <see cref="EndedColour" />.</summary>
    public static readonly DependencyProperty EndedColourProperty = Colour(nameof(EndedColour), Brushes.DimGray);

    /// <summary>The property behind <see cref="WaitingColour" />.</summary>
    public static readonly DependencyProperty WaitingColourProperty = Colour(nameof(WaitingColour), Brushes.Gray);

    /// <summary>The property behind <see cref="TextScale" />.</summary>
    public static readonly DependencyProperty TextScaleProperty = DependencyProperty.Register(
        nameof(TextScale), typeof(double), typeof(RunbookCanvas), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    // At a text size of 100%: a step's box grows with the text, the gaps between them do not.
    private const double NodeWidth = 206;
    private const double NodeHeight = 64;
    private const double StageGap = 44;
    private const double LaneGap = 12;

    /// <summary>Takes the theme's colours and the text size, and is drawn again whenever they change.</summary>
    public RunbookCanvas()
    {
        SetResourceReference(TextScaleProperty, "Text.Scale");
        SetResourceReference(DoneColourProperty, "Success.Text");
        SetResourceReference(EndedColourProperty, "Border.Default");
        SetResourceReference(WaitingColourProperty, "Border.Strong");
    }

    /// <summary>How much larger than at 100% words are drawn: a step's box grows by as much.</summary>
    public double TextScale
    {
        get => (double)GetValue(TextScaleProperty);
        set => SetValue(TextScaleProperty, value);
    }

    private double Wide => Math.Round(NodeWidth * TextScale);

    private double High => Math.Round(NodeHeight * TextScale);

    /// <summary>A line's colour from a step that has done its part.</summary>
    public Brush DoneColour
    {
        get => (Brush)GetValue(DoneColourProperty);
        set => SetValue(DoneColourProperty, value);
    }

    /// <summary>A line's colour from a step that failed, was skipped or was stopped.</summary>
    public Brush EndedColour
    {
        get => (Brush)GetValue(EndedColourProperty);
        set => SetValue(EndedColourProperty, value);
    }

    /// <summary>A line's colour from a step still to come, under way, or turned off.</summary>
    public Brush WaitingColour
    {
        get => (Brush)GetValue(WaitingColourProperty);
        set => SetValue(WaitingColourProperty, value);
    }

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
            child.Measure(new Size(Wide, High));
            if (StepOf(child) is IDiagramStep step)
            {
                stages = Math.Max(stages, step.Stage + 1);
                lanes = Math.Max(lanes, step.LanesInStage);
            }
        }

        double width = (stages * Wide) + ((stages - 1) * StageGap);
        double height = (lanes * High) + ((lanes - 1) * LaneGap);
        return new Size(Math.Max(0, width), Math.Max(0, height));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in InternalChildren)
        {
            if (StepOf(child) is IDiagramStep step)
            {
                child.Arrange(Slot(step, finalSize.Height));
            }
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnVisualChildrenChanged(DependencyObject visualAdded, DependencyObject visualRemoved)
    {
        base.OnVisualChildrenChanged(visualAdded, visualRemoved);

        // The builder's steps change as they are edited: their lines are drawn again with them,
        // though the diagram may keep its size.
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        Dictionary<string, IDiagramStep> steps = [];
        foreach (IDiagramStep step in InternalChildren.OfType<UIElement>().Select(StepOf).OfType<IDiagramStep>())
        {
            steps[step.Id] = step;
        }

        foreach (IDiagramStep to in steps.Values)
        {
            foreach (IDiagramStep from in to.DependsOn.Where(steps.ContainsKey).Select(id => steps[id]))
            {
                DrawLine(dc, from, to);
            }
        }
    }

    private static IDiagramStep? StepOf(UIElement child) => (child as FrameworkElement)?.DataContext as IDiagramStep;

    // A column's steps sit round the middle of the diagram, so a lone step lines up with the
    // middle one of three.
    private Rect Slot(IDiagramStep step, double height)
    {
        double block = (step.LanesInStage * High) + ((step.LanesInStage - 1) * LaneGap);
        double top = ((height - block) / 2) + (step.Lane * (High + LaneGap));
        return new Rect(step.Stage * (Wide + StageGap), top, Wide, High);
    }

    private void DrawLine(DrawingContext dc, IDiagramStep from, IDiagramStep to)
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
    private Brush ColourOf(StepState state) => state switch
    {
        StepState.Succeeded => DoneColour,
        StepState.Failed or StepState.Skipped or StepState.Stopped => EndedColour,
        StepState.Waiting or StepState.Running or StepState.TurnedOff or StepState.NotNeeded => WaitingColour,
        _ => WaitingColour,
    };

    private static DependencyProperty Colour(string name, Brush fallback) => DependencyProperty.Register(
        name, typeof(Brush), typeof(RunbookCanvas), new FrameworkPropertyMetadata(fallback, FrameworkPropertyMetadataOptions.AffectsRender));
}
