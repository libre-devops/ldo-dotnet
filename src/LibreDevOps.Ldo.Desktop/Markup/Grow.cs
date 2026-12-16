using System.Windows;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>
/// A width worked out for a text size of 100% (a table's column, measured from its words), drawn
/// as much larger as the text is, and again whenever the text size changes:
/// <c>m:Grow.Width="{Binding Width}"</c> in place of a Width.
/// </summary>
public static class Grow
{
    /// <summary>The width at 100%, which the element is drawn at times the text size.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.RegisterAttached(
        "Width", typeof(double), typeof(Grow), new PropertyMetadata(double.NaN, OnChanged));

    // How much larger than at 100% words are drawn: taken by name, so it follows a change.
    private static readonly DependencyProperty ScaleProperty = DependencyProperty.RegisterAttached(
        "Scale", typeof(double), typeof(Grow), new PropertyMetadata(1.0, OnChanged));

    /// <summary>The width at 100%.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Its width at 100%, or NaN when none is set.</returns>
    public static double GetWidth(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(WidthProperty);
    }

    /// <summary>Sets the width at 100%.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Its width at 100%.</param>
    public static void SetWidth(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(WidthProperty, value);
    }

    private static void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        if (e.Property == WidthProperty && element.ReadLocalValue(ScaleProperty) == DependencyProperty.UnsetValue)
        {
            element.SetResourceReference(ScaleProperty, "Text.Scale");
        }

        double width = GetWidth(element);
        element.Width = double.IsNaN(width) ? double.NaN : Math.Round(width * (double)element.GetValue(ScaleProperty));
    }
}
