using System.Windows;
using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Runs;

/// <summary>
/// A bar of two or three parts that goes onto more lines rather than squeeze one: its first child
/// at the left, its last at the right, and, when there are three, the one between them in the room
/// left, wrapped there. Where that room is less than <see cref="MiddleWidth" /> and the middle part
/// is longer than it, the middle part goes on a line of its own under the other two. Where the first
/// and last parts don't fit side by side, the last goes on a line of its own under the first, at the
/// left, and the middle under both. A part on a line of its own has the bar's whole width to wrap
/// in, and a part that is collapsed takes no room.
/// </summary>
public sealed class FoldingBar : Panel
{
    /// <summary>The property behind <see cref="Gap" />.</summary>
    public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
        nameof(Gap), typeof(double), typeof(FoldingBar), new FrameworkPropertyMetadata(16.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The property behind <see cref="LineGap" />.</summary>
    public static readonly DependencyProperty LineGapProperty = DependencyProperty.Register(
        nameof(LineGap), typeof(double), typeof(FoldingBar), new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The property behind <see cref="MiddleWidth" />.</summary>
    public static readonly DependencyProperty MiddleWidthProperty = DependencyProperty.Register(
        nameof(MiddleWidth), typeof(double), typeof(FoldingBar), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    // How the bar was folded when it was last measured, for the arrange that follows.
    private (bool LastUnder, bool MiddleUnder) folded;

    /// <summary>The room between two parts side by side.</summary>
    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    /// <summary>The room between two lines.</summary>
    public double LineGap
    {
        get => (double)GetValue(LineGapProperty);
        set => SetValue(LineGapProperty, value);
    }

    /// <summary>The least room the middle part is given beside the others, unless it fits on one line in less.</summary>
    public double MiddleWidth
    {
        get => (double)GetValue(MiddleWidthProperty);
        set => SetValue(MiddleWidthProperty, value);
    }

    /// <summary>Whether the last part went under the first when the bar was last measured.</summary>
    public bool IsLastUnder => folded.LastUnder;

    /// <summary>Whether the middle part went on a line of its own when the bar was last measured.</summary>
    public bool IsMiddleUnder => folded.MiddleUnder;

    /// <summary>How a bar of a width folds, with its parts as wide as they are on one line; a part that is not there is 0 wide.</summary>
    /// <param name="bar">The bar's width.</param>
    /// <param name="first">The first part's width.</param>
    /// <param name="middle">The middle part's width.</param>
    /// <param name="last">The last part's width.</param>
    /// <param name="gap">The room between two parts side by side.</param>
    /// <param name="middleWidth">The least room the middle part is given beside the others.</param>
    /// <returns>Whether the last part goes under the first, and whether the middle part goes on a line of its own.</returns>
    public static (bool LastUnder, bool MiddleUnder) Fold(double bar, double first, double middle, double last, double gap, double middleWidth)
    {
        bool lastUnder = first > 0 && last > 0 && first + gap + last > bar;
        double room = bar - Beside(first, gap) - Beside(last, gap);
        // With no room at all beside the others, the middle part goes under whatever its least width.
        bool tight = room <= 0 || room < middleWidth;
        bool cramped = middle > room && tight;
        bool middleUnder = middle > 0 && (lastUnder || cramped);
        return (lastUnder, middleUnder);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        (UIElement? first, UIElement? middle, UIElement? last) = Parts();
        Size open = new(double.PositiveInfinity, double.PositiveInfinity);
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(open);
        }

        double bar = availableSize.Width;
        if (double.IsPositiveInfinity(bar))
        {
            folded = default;
            double wide = Beside(WidthOf(first), Gap) + Beside(WidthOf(middle), Gap) + Beside(WidthOf(last), Gap);
            return new Size(Math.Max(0, wide - Gap), Math.Max(HeightOf(first), Math.Max(HeightOf(middle), HeightOf(last))));
        }

        folded = Fold(bar, WidthOf(first), WidthOf(middle), WidthOf(last), Gap, MiddleWidth);
        Size whole = new(bar, double.PositiveInfinity);
        if (folded.LastUnder || WidthOf(first) > bar)
        {
            first?.Measure(whole);
        }

        if (folded.LastUnder || WidthOf(last) > bar)
        {
            last?.Measure(whole);
        }

        middle?.Measure(folded.MiddleUnder ? whole : new Size(MiddleRoom(bar, first, last), double.PositiveInfinity));
        double height = folded.LastUnder
            ? Lines([HeightOf(first), HeightOf(last), HeightOf(middle)])
            : Lines([LineHeight(first, middle, last), folded.MiddleUnder ? HeightOf(middle) : 0]);
        return new Size(bar, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        (UIElement? first, UIElement? middle, UIElement? last) = Parts();
        double bar = finalSize.Width;
        foreach (UIElement child in InternalChildren)
        {
            // Only the three parts are drawn: any other child is given no room.
            if (child != first && child != middle && child != last)
            {
                child.Arrange(default);
            }
        }

        if (folded.LastUnder)
        {
            double top = 0;
            UIElement?[] lines = [first, last, middle];
            foreach (UIElement? part in lines)
            {
                part?.Arrange(new Rect(0, top, bar, HeightOf(part)));
                top += HeightOf(part) > 0 ? HeightOf(part) + LineGap : 0;
            }

            return finalSize;
        }

        // On one line, as a grid's row would have them, the parts share the bar's whole height.
        double line = folded.MiddleUnder ? LineHeight(first, middle, last) : Math.Max(LineHeight(first, middle, last), finalSize.Height);
        first?.Arrange(new Rect(0, 0, WidthOf(first), line));
        last?.Arrange(new Rect(Math.Max(0, bar - WidthOf(last)), 0, WidthOf(last), line));
        middle?.Arrange(folded.MiddleUnder
            ? new Rect(0, line > 0 ? line + LineGap : 0, bar, HeightOf(middle))
            : new Rect(Beside(WidthOf(first), Gap), 0, MiddleRoom(bar, first, last), line));
        return finalSize;
    }

    // A part's width with the gap after it, or nothing when it takes no room.
    private static double Beside(double width, double gap) => width > 0 ? width + gap : 0;

    private static double WidthOf(UIElement? part) => part?.DesiredSize.Width ?? 0;

    private static double HeightOf(UIElement? part) => part?.DesiredSize.Height ?? 0;

    // The first line's height: the first and last parts, and the middle one while it is beside them.
    private double LineHeight(UIElement? first, UIElement? middle, UIElement? last) =>
        Math.Max(HeightOf(first), Math.Max(HeightOf(last), folded.MiddleUnder ? 0 : HeightOf(middle)));

    // Lines one above the other, with a gap between those that take room.
    private double Lines(double[] heights)
    {
        double[] taken = [.. heights.Where(height => height > 0)];
        return taken.Sum() + (Math.Max(0, taken.Length - 1) * LineGap);
    }

    private double MiddleRoom(double bar, UIElement? first, UIElement? last) =>
        Math.Max(0, bar - Beside(WidthOf(first), Gap) - Beside(WidthOf(last), Gap));

    private (UIElement? First, UIElement? Middle, UIElement? Last) Parts() =>
        (InternalChildren.Count > 0 ? InternalChildren[0] : null,
         InternalChildren.Count > 2 ? InternalChildren[1] : null,
         InternalChildren.Count > 1 ? InternalChildren[^1] : null);
}
