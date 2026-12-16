using System.Globalization;
using System.Windows.Data;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>Whether two bound values are the same: a tab's own value and the one chosen.</summary>
public sealed class SameConverter : IMultiValueConverter
{
    /// <inheritdoc />
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values is [var first, var second] && Equals(first, second);

    /// <inheritdoc />
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
