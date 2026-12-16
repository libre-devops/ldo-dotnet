using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>
/// Shows a text only while it says something, so that a screen reader is not told of an empty one
/// with no place. Bound to the text's own Text: one made of Runs has an empty Text, so it is not
/// for those.
/// </summary>
public sealed class ShownWhenSaidConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string { Length: > 0 } ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
