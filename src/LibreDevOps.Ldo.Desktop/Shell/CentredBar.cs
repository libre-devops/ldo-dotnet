using System.Windows;
using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Shell;

/// <summary>
/// The header's three parts: the first at the left, the last at the right, and the middle one
/// (the search box) centred on the whole window, as wide as <see cref="MiddleWidth" /> allows.
/// When the window is too narrow for that, the middle one sits between the other two and
/// shrinks to the room left, so it is never drawn over them.
/// </summary>
public sealed class CentredBar : Panel
{
    /// <summary>The property behind <see cref="MiddleWidth" />.</summary>
    public static readonly DependencyProperty MiddleWidthProperty = DependencyProperty.Register(
        nameof(MiddleWidth), typeof(double), typeof(CentredBar), new FrameworkPropertyMetadata(380.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The property behind <see cref="Gap" />.</summary>
    public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
        nameof(Gap), typeof(double), typeof(CentredBar), new FrameworkPropertyMetadata(24.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>How wide the middle part is when there is room.</summary>
    public double MiddleWidth
    {
        get => (double)GetValue(MiddleWidthProperty);
        set => SetValue(MiddleWidthProperty, value);
    }

    /// <summary>The least room between the middle part and either side.</summary>
    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    /// <summary>Where the middle part goes in a bar of a width, with the sides as wide as given.</summary>
    /// <param name="bar">The bar's width.</param>
    /// <param name="left">The left part's width.</param>
    /// <param name="right">The right part's width.</param>
    /// <param name="wanted">How wide the middle part would be.</param>
    /// <param name="gap">The least room beside it.</param>
    /// <returns>Its left edge and its width.</returns>
    public static (double X, double Width) Middle(double bar, double left, double right, double wanted, double gap)
    {
        double from = left + gap;
        double to = bar - right - gap;
        double width = Math.Clamp(to - from, 0, wanted);
        double centred = (bar - width) / 2;
        return (Math.Clamp(centred, from, Math.Max(from, to - width)), width);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        (UIElement? left, UIElement? middle, UIElement? right) = Parts();
        Size open = new(double.PositiveInfinity, availableSize.Height);
        left?.Measure(open);
        right?.Measure(open);
        double sides = WidthOf(left) + WidthOf(right);
        double room = double.IsInfinity(availableSize.Width) ? MiddleWidth : Math.Max(0, availableSize.Width - sides - (2 * Gap));
        middle?.Measure(new Size(Math.Min(room, MiddleWidth), availableSize.Height));
        double height = Math.Max(HeightOf(left), Math.Max(HeightOf(middle), HeightOf(right)));
        double width = double.IsInfinity(availableSize.Width) ? sides + (2 * Gap) + MiddleWidth : availableSize.Width;
        return new Size(width, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        (UIElement? left, UIElement? middle, UIElement? right) = Parts();
        double leftWidth = WidthOf(left);
        double rightWidth = WidthOf(right);
        left?.Arrange(new Rect(0, 0, leftWidth, finalSize.Height));
        right?.Arrange(new Rect(Math.Max(leftWidth, finalSize.Width - rightWidth), 0, rightWidth, finalSize.Height));
        (double x, double width) = Middle(finalSize.Width, leftWidth, rightWidth, MiddleWidth, Gap);
        middle?.Arrange(new Rect(x, 0, width, finalSize.Height));
        return finalSize;
    }

    private static double WidthOf(UIElement? part) => part?.DesiredSize.Width ?? 0;

    private static double HeightOf(UIElement? part) => part?.DesiredSize.Height ?? 0;

    private (UIElement? Left, UIElement? Middle, UIElement? Right) Parts() =>
        (InternalChildren.Count > 0 ? InternalChildren[0] : null,
         InternalChildren.Count > 1 ? InternalChildren[1] : null,
         InternalChildren.Count > 2 ? InternalChildren[2] : null);
}
