using System.Windows;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>
/// Whether a view is narrow for its text: narrower than <c>Below</c>, a width at a text size of
/// 100% that grows with the text size, as the run page's own rule does. The view's layout follows
/// <c>Is</c> by its triggers, so panes beside each other on a 1280 window at 100% go one under
/// another on a narrower window or at a larger text size, rather than squeeze what is in them.
/// </summary>
public static class Narrow
{
    /// <summary>The width, at a text size of 100%, below which the view is narrow; 0 for never.</summary>
    public static readonly DependencyProperty BelowProperty = DependencyProperty.RegisterAttached(
        "Below", typeof(double), typeof(Narrow), new PropertyMetadata(0.0, OnBelowChanged));

    private static readonly DependencyPropertyKey IsKey = DependencyProperty.RegisterAttachedReadOnly(
        "Is", typeof(bool), typeof(Narrow), new PropertyMetadata(false));

    /// <summary>Whether the view is narrow for its text.</summary>
    public static readonly DependencyProperty IsProperty = IsKey.DependencyProperty;

    // How much larger than at 100% words are drawn: taken by name, so a change of text size is
    // followed as a change of width is.
    private static readonly DependencyProperty ScaleProperty = DependencyProperty.RegisterAttached(
        "Scale", typeof(double), typeof(Narrow), new PropertyMetadata(1.0, (sender, _) => Fit(sender)));

    /// <summary>The width, at a text size of 100%, below which a view is narrow.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The width; 0 for never.</returns>
    public static double GetBelow(DependencyObject view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return (double)view.GetValue(BelowProperty);
    }

    /// <summary>Sets the width, at a text size of 100%, below which a view is narrow.</summary>
    /// <param name="view">The view.</param>
    /// <param name="value">The width; 0 for never.</param>
    public static void SetBelow(DependencyObject view, double value)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.SetValue(BelowProperty, value);
    }

    /// <summary>Whether a view is narrow for its text.</summary>
    /// <param name="view">The view.</param>
    /// <returns>True when it is.</returns>
    public static bool GetIs(DependencyObject view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return (bool)view.GetValue(IsProperty);
    }

    /// <summary>Whether a view of a width is narrow for its text: a view not yet laid out is not.</summary>
    /// <param name="width">The view's width.</param>
    /// <param name="below">The width, at a text size of 100%, below which it is narrow.</param>
    /// <param name="scale">How much larger than at 100% words are drawn.</param>
    /// <returns>True when it is narrow.</returns>
    public static bool IsNarrowAt(double width, double below, double scale) => width > 0 && width < below * scale;

    private static void OnBelowChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is FrameworkElement view)
        {
            view.SizeChanged -= OnSizeChanged;
            view.SizeChanged += OnSizeChanged;
            view.SetResourceReference(ScaleProperty, "Text.Scale");
            Fit(view);
        }
    }

    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) => Fit((DependencyObject)sender);

    private static void Fit(DependencyObject sender)
    {
        if (sender is FrameworkElement view)
        {
            view.SetValue(IsKey, IsNarrowAt(view.ActualWidth, GetBelow(view), (double)view.GetValue(ScaleProperty)));
        }
    }
}
