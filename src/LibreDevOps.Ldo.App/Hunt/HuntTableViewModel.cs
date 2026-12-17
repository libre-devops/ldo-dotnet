using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>Which way a column is sorted.</summary>
public enum SortWay
{
    /// <summary>Not sorted by this column.</summary>
    None,

    /// <summary>Smallest first.</summary>
    Up,

    /// <summary>Largest first.</summary>
    Down,
}

/// <summary>A column of the results: its name, how wide it is drawn, and whether the rows are sorted by it.</summary>
public sealed partial class HuntColumnViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>Makes the column.</summary>
    /// <param name="index">Where it is, counting from 0.</param>
    /// <param name="name">Its name.</param>
    /// <param name="width">How wide it is drawn, in pixels.</param>
    public HuntColumnViewModel(int index, string name, double width) => (Index, Name, Width) = (index, name, width);

    /// <summary>Where it is, counting from 0.</summary>
    public int Index { get; }

    /// <summary>Its name.</summary>
    public string Name { get; }

    /// <summary>How wide it is drawn, in pixels.</summary>
    public double Width { get; }

    /// <summary>Which way the rows are sorted by it.</summary>
    [ObservableProperty]
    public partial SortWay Sort { get; set; }
}

/// <summary>A cell as drawn: its text, its column's width, and which column it is in.</summary>
/// <param name="Text">The text, as the service gave it: what a filter, a copy or a save takes.</param>
/// <param name="Width">The column's width, in pixels.</param>
/// <param name="Column">Which column it is in, counting from 0.</param>
public sealed record HuntCell(string Text, double Width, int Column)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Shown;

    /// <summary>The text as drawn: a time in UTC in the time zone chosen for times, anything else as it is.</summary>
    public string Shown { get; init; } = Text;
}

/// <summary>
/// The table a hunt gave, as it is looked at: sorted by a column when its heading is clicked
/// (numbers as numbers), and narrowed to the rows holding every word typed in the find box. Copy
/// and save take the rows as they are shown.
/// </summary>
public sealed partial class HuntTableViewModel : ObservableObject
{
    // A column is drawn wide enough for its longest text among the first rows, within these bounds.
    private const int RowsMeasured = 500;
    private const double PerCharacter = 7.8;
    private const double Padding = 28;
    private const double Narrowest = 72;
    private const double Widest = 420;

    private readonly HuntResult result;
    private readonly TimeZoneInfo zone;

    /// <summary>Makes the table for a result.</summary>
    /// <param name="result">What the hunt gave.</param>
    /// <param name="zone">The time zone times are shown in; UTC when null.</param>
    public HuntTableViewModel(HuntResult result, TimeZoneInfo? zone = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        this.result = result;
        this.zone = zone ?? TimeZoneInfo.Utc;
        Columns = [.. result.Columns.Select((name, index) => new HuntColumnViewModel(index, name, WidthOf(result, index)))];
        TotalWidth = Columns.Sum(column => column.Width) + 36;
        ShownRows = result.Rows;
        Show();
    }

    /// <summary>The columns, in order.</summary>
    public IReadOnlyList<HuntColumnViewModel> Columns { get; }

    /// <summary>How wide every column is together, with the table's margins.</summary>
    public double TotalWidth { get; }

    /// <summary>The rows shown, each a cell for each column.</summary>
    public ObservableCollection<IReadOnlyList<HuntCell>> Rows { get; } = [];

    /// <summary>The rows shown, as text, in the order shown.</summary>
    public IReadOnlyList<IReadOnlyList<string>> ShownRows { get; private set; }

    /// <summary>The column names.</summary>
    public IReadOnlyList<string> ColumnNames => result.Columns;

    /// <summary>
    /// The line that keeps, or leaves out, the rows holding a cell's value, written for the cell's
    /// column and type; null when it cannot be written safely.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <param name="keep">True to keep only those rows, false to leave them out.</param>
    /// <returns>The line, or null.</returns>
    public string? FilterLine(HuntCell cell, bool keep)
    {
        ArgumentNullException.ThrowIfNull(cell);
        return KqlFilter.Where(result.Columns[cell.Column], result.TypeOf(cell.Column), cell.Text, keep);
    }

    /// <summary>The words typed in the find box.</summary>
    [ObservableProperty]
    public partial string Find { get; set; } = string.Empty;

    /// <summary>How many rows are shown of how many, or empty when all are.</summary>
    [ObservableProperty]
    public partial string ShownText { get; private set; } = string.Empty;

    partial void OnFindChanged(string value) => Show();

    // A click on the column sorted by turns it round; a click on another sorts by that one, smallest first.
    [RelayCommand]
    private void SortBy(HuntColumnViewModel? column)
    {
        if (column is null)
        {
            return;
        }

        SortWay way = column.Sort == SortWay.Up ? SortWay.Down : SortWay.Up;
        foreach (HuntColumnViewModel other in Columns)
        {
            other.Sort = SortWay.None;
        }

        column.Sort = way;
        Show();
    }

    private void Show()
    {
        string[] words = Find.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<IReadOnlyList<string>> rows = result.Rows.Where(row => words.All(word => row.Any(cell => cell.Contains(word, StringComparison.OrdinalIgnoreCase))));
        if (Columns.FirstOrDefault(column => column.Sort != SortWay.None) is { } sorted)
        {
            IComparer<string> order = Numeric(sorted.Index) ? NumberOrder.Instance : StringComparer.OrdinalIgnoreCase;
            rows = sorted.Sort == SortWay.Up ? rows.OrderBy(row => row[sorted.Index], order) : rows.OrderByDescending(row => row[sorted.Index], order);
        }

        ShownRows = [.. rows];
        Rows.Clear();
        foreach (IReadOnlyList<string> row in ShownRows)
        {
            Rows.Add([.. row.Select((cell, index) => new HuntCell(cell, Columns[index].Width, index) { Shown = TimeCells.Shown(cell, zone) })]);
        }

        ShownText = ShownRows.Count == result.Rows.Count ? string.Empty : AppTexts.HuntShown.Format(new TextValue("shown", ShownRows.Count), new TextValue("count", result.Rows.Count));
        OnPropertyChanged(nameof(ShownRows));
    }

    // A column is sorted as numbers when every cell in it that holds something is one.
    private bool Numeric(int index) =>
        result.Rows.Any(row => row[index].Length > 0) && result.Rows.All(row => row[index].Length == 0 || double.TryParse(row[index], NumberStyles.Float, CultureInfo.InvariantCulture, out _));

    private static double WidthOf(HuntResult result, int index)
    {
        int longest = result.Columns[index].Length;
        foreach (IReadOnlyList<string> row in result.Rows.Take(RowsMeasured))
        {
            longest = Math.Max(longest, row[index].Length);
        }

        return Math.Clamp((longest * PerCharacter) + Padding, Narrowest, Widest);
    }

    // Empty cells sort before every number.
    private sealed class NumberOrder : IComparer<string>
    {
        public static NumberOrder Instance { get; } = new();

        public int Compare(string? x, string? y) => Value(x).CompareTo(Value(y));

        private static double Value(string? text) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : double.NegativeInfinity;
    }
}
