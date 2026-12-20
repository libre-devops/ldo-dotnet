using System.Windows;
using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Builder;

/// <summary>
/// Draws a pick box's entry one way in its closed box and another in its open list, as a hunt from
/// the library is: a line of each in the box, and in the list its name over what it is for,
/// wrapped, so a long description neither runs off the window nor is cut. Each asks with the
/// presenter it draws in, which belongs to the box or to a row of the list. The box with nothing
/// picked shows nothing.
/// </summary>
public sealed class PickTemplates : DataTemplateSelector
{
    /// <summary>Gets or sets how an entry is drawn in the closed box.</summary>
    public DataTemplate? Box { get; set; }

    /// <summary>Gets or sets how an entry is drawn as a row of the open list.</summary>
    public DataTemplate? List { get; set; }

    /// <inheritdoc />
    public override DataTemplate? SelectTemplate(object item, DependencyObject container) =>
        item is null or string ? null
        : container is FrameworkElement { TemplatedParent: ComboBox } ? Box
        : List;
}
