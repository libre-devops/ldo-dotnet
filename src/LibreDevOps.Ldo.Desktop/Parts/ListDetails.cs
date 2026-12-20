using System.Windows;
using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Parts;

/// <summary>
/// A list, its first child, with the details of the row chosen, its second, beside it at
/// <see cref="DetailsWidth" />, or at <see cref="DetailsShare" /> of the room where that is set, or
/// under it at the list's whole width where beside it the list would have less than
/// <see cref="ListWidth" />: so a table keeps the columns that say what a row is at any text size.
/// It is the rest of a page that scrolls, as the run page's is. Measured with no limit on height, it
/// asks for no more than <see cref="ListHeight" /> for the list, and for the details beside it, and
/// <see cref="DetailsHeight" /> for the details under it, as <see cref="FillRest" /> does, so the
/// scrollers in each still scroll and the page scrolls only when the window is shorter than that.
/// Given more height than it asked for, as the rest of a page in a taller window is, it measures them
/// again at that height, so the list fills it. Each is measured with no limit in the page, so a list
/// that grows makes the page measure again. A collapsed child takes no room. The widths and heights
/// follow the text size unless a page sets its own.
/// </summary>
public sealed class ListDetails : Panel
{
    /// <summary>The property behind <see cref="DetailsWidth" />.</summary>
    public static readonly DependencyProperty DetailsWidthProperty = DependencyProperty.Register(
        nameof(DetailsWidth), typeof(double), typeof(ListDetails), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The property behind <see cref="DetailsShare" />.</summary>
    public static readonly DependencyProperty DetailsShareProperty = DependencyProperty.Register(
        nameof(DetailsShare), typeof(double), typeof(ListDetails), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The property behind <see cref="ListWidth" />.</summary>
    public static readonly DependencyProperty ListWidthProperty = DependencyProperty.Register(
        nameof(ListWidth), typeof(double), typeof(ListDetails), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The property behind <see cref="ListHeight" />.</summary>
    public static readonly DependencyProperty ListHeightProperty = DependencyProperty.Register(
        nameof(ListHeight), typeof(double), typeof(ListDetails), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The property behind <see cref="DetailsHeight" />.</summary>
    public static readonly DependencyProperty DetailsHeightProperty = DependencyProperty.Register(
        nameof(DetailsHeight), typeof(double), typeof(ListDetails), new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The property behind <see cref="Gap" />.</summary>
    public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
        nameof(Gap), typeof(double), typeof(ListDetails), new FrameworkPropertyMetadata(16.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Makes a panel whose widths and heights are the theme's, at the text size chosen.</summary>
    public ListDetails()
    {
        SetResourceReference(ListWidthProperty, "Width.560");
        SetResourceReference(ListHeightProperty, "Height.300");
        SetResourceReference(DetailsHeightProperty, "Height.300");
    }

    /// <summary>How wide the details are beside the list.</summary>
    public double DetailsWidth
    {
        get => (double)GetValue(DetailsWidthProperty);
        set => SetValue(DetailsWidthProperty, value);
    }

    /// <summary>
    /// The share, from 0 to 1, of the room beside the gap that the details take, in place of
    /// <see cref="DetailsWidth" />: so the two keep their proportions as the window widens. 0 for none.
    /// </summary>
    public double DetailsShare
    {
        get => (double)GetValue(DetailsShareProperty);
        set => SetValue(DetailsShareProperty, value);
    }

    /// <summary>The least width the list keeps beside the details; with less, the details go under it.</summary>
    public double ListWidth
    {
        get => (double)GetValue(ListWidthProperty);
        set => SetValue(ListWidthProperty, value);
    }

    /// <summary>The most the list asks for in a page that scrolls: a few rows, which then scroll inside it.</summary>
    public double ListHeight
    {
        get => (double)GetValue(ListHeightProperty);
        set => SetValue(ListHeightProperty, value);
    }

    /// <summary>The most height the details take under the list; more scrolls inside them.</summary>
    public double DetailsHeight
    {
        get => (double)GetValue(DetailsHeightProperty);
        set => SetValue(DetailsHeightProperty, value);
    }

    /// <summary>The room between the list and the details beside it.</summary>
    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    /// <summary>Whether the details went under the list when it was last measured, for the arrange that follows.</summary>
    public bool IsUnder { get; private set; }

    // Whether it was last measured with no limit on height, what it asked for then, and the height it
    // was last given where that was more: its parts are measured again at that, so they fill it.
    private bool open;
    private double asked;
    private double given;

    /// <summary>Whether, at a width, the details go under the list rather than squeeze it.</summary>
    /// <param name="width">The panel's width.</param>
    /// <param name="detailsWidth">How wide the details are beside the list.</param>
    /// <param name="listWidth">The least width the list keeps beside them.</param>
    /// <param name="gap">The room between the two.</param>
    /// <returns>True when the list would have less than its least width beside the details.</returns>
    public static bool IsUnderAt(double width, double detailsWidth, double listWidth, double gap) =>
        width - detailsWidth - gap < listWidth;

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        (UIElement? list, UIElement? details) = Parts();
        double width = availableSize.Width;
        IsUnder = details is not null && !double.IsPositiveInfinity(width) && IsUnderAt(width, Beside(width), ListWidth, Gap);
        open = double.IsPositiveInfinity(availableSize.Height);
        if (!open)
        {
            return Fit(list, details, width, availableSize.Height);
        }

        Size least;
        if (details is not null && IsUnder)
        {
            details.Measure(new Size(width, DetailsHeight));
            list?.Measure(new Size(width, ListHeight));
            least = new Size(Finite(width, Math.Max(WidthOf(list), WidthOf(details))), HeightOf(list) + HeightOf(details));
        }
        else
        {
            least = Fit(list, details, width, ListHeight);
        }

        asked = least.Height;
        if (given > asked)
        {
            _ = Fit(list, details, width, given);
        }

        return least;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        // In a page that scrolls, given more than it asked for, or no longer more, its parts are
        // measured again at the height given. Only a change of height does that, so it settles.
        double more = open && finalSize.Height > asked + 0.5 ? finalSize.Height : 0;
        if (Math.Abs(more - given) > 0.5)
        {
            given = more;
            InvalidateMeasure();
        }

        (UIElement? list, UIElement? details) = Parts();
        foreach (UIElement child in InternalChildren)
        {
            // Only the list and its details are drawn: any other child is given no room.
            if (child != list && child != details)
            {
                child.Arrange(default);
            }
        }

        double width = finalSize.Width;
        if (details is null)
        {
            list?.Arrange(new Rect(0, 0, width, finalSize.Height));
        }
        else if (IsUnder)
        {
            // The details straight under the list's rows, not at the foot of the room.
            double listHeight = Math.Min(HeightOf(list), Math.Max(0, finalSize.Height - HeightOf(details)));
            list?.Arrange(new Rect(0, 0, width, listHeight));
            details.Arrange(new Rect(0, listHeight, width, HeightOf(details)));
        }
        else
        {
            double beside = Beside(width);
            double listWidth = Math.Max(0, width - beside - Gap);
            list?.Arrange(new Rect(0, 0, listWidth, finalSize.Height));
            details.Arrange(new Rect(Math.Max(0, width - beside), 0, Math.Min(width, beside), finalSize.Height));
        }

        return finalSize;
    }

    // Measures the parts in a height: the list and the details beside it in all of it, or the
    // details under the list in what they need up to their most, and the list in the rest.
    private Size Fit(UIElement? list, UIElement? details, double width, double height)
    {
        if (details is null)
        {
            list?.Measure(new Size(width, height));
            return new Size(Finite(width, WidthOf(list)), HeightOf(list));
        }

        if (IsUnder)
        {
            details.Measure(new Size(width, Math.Min(DetailsHeight, height)));
            list?.Measure(new Size(width, Math.Max(0, height - HeightOf(details))));
            return new Size(Finite(width, Math.Max(WidthOf(list), WidthOf(details))), HeightOf(list) + HeightOf(details));
        }

        double beside = Beside(width);
        list?.Measure(new Size(Math.Max(0, width - beside - Gap), height));
        details.Measure(new Size(beside, height));
        return new Size(Finite(width, WidthOf(list) + Gap + beside), Math.Max(HeightOf(list), HeightOf(details)));
    }

    // How wide the details are beside the list at a width: their share of the room, or their own width.
    private double Beside(double width) =>
        DetailsShare > 0 && !double.IsPositiveInfinity(width) ? DetailsShare * Math.Max(0, width - Gap) : DetailsWidth;

    private static double WidthOf(UIElement? part) => part?.DesiredSize.Width ?? 0;

    private static double HeightOf(UIElement? part) => part?.DesiredSize.Height ?? 0;

    // With no limit on width, as inside a sideways scroller, the panel is as wide as its parts.
    private static double Finite(double width, double parts) => double.IsPositiveInfinity(width) ? parts : width;

    // The list and the details: a collapsed one is not there.
    private (UIElement? List, UIElement? Details) Parts()
    {
        UIElement? list = InternalChildren.Count > 0 && InternalChildren[0].Visibility != Visibility.Collapsed ? InternalChildren[0] : null;
        UIElement? details = InternalChildren.Count > 1 && InternalChildren[1].Visibility != Visibility.Collapsed ? InternalChildren[1] : null;
        return (list, details);
    }
}
