using System.Windows;
using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Parts;

/// <summary>A plain table of text: a row of column names, then the rows.</summary>
public sealed partial class ResultTable : UserControl
{
    /// <summary>The property behind <see cref="Columns" />.</summary>
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
        nameof(Columns), typeof(IReadOnlyList<string>), typeof(ResultTable), new PropertyMetadata(null));

    /// <summary>The property behind <see cref="Rows" />.</summary>
    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
        nameof(Rows), typeof(IReadOnlyList<IReadOnlyList<string>>), typeof(ResultTable), new PropertyMetadata(null));

    /// <summary>The property behind <see cref="RowHeight" />.</summary>
    public static readonly DependencyProperty RowHeightProperty = DependencyProperty.Register(
        nameof(RowHeight), typeof(double), typeof(ResultTable), new PropertyMetadata(36.0));

    /// <summary>Makes the table.</summary>
    public ResultTable() => InitializeComponent();

    /// <summary>The column names, in order.</summary>
    public IReadOnlyList<string>? Columns
    {
        get => (IReadOnlyList<string>?)GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    /// <summary>The rows. Each has one value for each column.</summary>
    public IReadOnlyList<IReadOnlyList<string>>? Rows
    {
        get => (IReadOnlyList<IReadOnlyList<string>>?)GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    /// <summary>How tall each row is.</summary>
    public double RowHeight
    {
        get => (double)GetValue(RowHeightProperty);
        set => SetValue(RowHeightProperty, value);
    }
}
