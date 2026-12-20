using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// A table of results as it is looked at, on the Hunting page and in a runbook's step: each column
/// as wide as its words within bounds, sorted by a column when its heading is clicked (numbers as
/// numbers), and narrowed to the rows holding every word typed in the find box. Copy and save take
/// the rows as they are shown. A row may lead to a page whose address the step built, and the row
/// chosen is the one the button beside the table opens.
/// </summary>
public sealed partial class ResultGridViewModel : ObservableObject
{
    // A column is drawn wide enough for its longest text among the first rows, within these bounds.
    private const int RowsMeasured = 500;
    private const double PerCharacter = 7.8;
    private const double Padding = 28;
    private const double Narrowest = 72;
    private const double Widest = 420;

    private readonly IReadOnlyList<IReadOnlyList<string>> rows;
    private readonly IReadOnlyList<Uri?> links;
    private readonly TimeZoneInfo zone;
    private readonly int mostDrawn;

    /// <summary>Makes the table.</summary>
    /// <param name="columns">The column names, in order.</param>
    /// <param name="rows">The rows, each a value for each column, as the service gave them.</param>
    /// <param name="zone">The time zone times are shown in; UTC when null.</param>
    /// <param name="links">
    /// The page each row leads to, in the rows' order, as the step built them: none when null or
    /// empty, and one that is not https is left out.
    /// </param>
    /// <param name="mostDrawn">The most rows drawn, or 0 for every row. Copy and save take every row shown all the same.</param>
    /// <exception cref="ArgumentException">There are links, but not one for each row.</exception>
    public ResultGridViewModel(IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rows, TimeZoneInfo? zone = null, IReadOnlyList<Uri?>? links = null, int mostDrawn = 0)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(mostDrawn);
        if (links is { Count: > 0 } && links.Count != rows.Count)
        {
            throw new ArgumentException("A table's links are one for each row, or none.", nameof(links));
        }

        this.rows = rows;
        this.links = [.. (links ?? []).Select(link => link is not null && StepLinks.IsSafe(link) ? link : null)];
        this.zone = zone ?? TimeZoneInfo.Utc;
        this.mostDrawn = mostDrawn;
        ColumnNames = columns;
        Columns = [.. columns.Select((name, index) => new ResultColumnViewModel(index, name, WidthOf(name, index)))];
        TotalWidth = Columns.Sum(column => column.Width) + 36;
        HasLinks = this.links.Any(link => link is not null);
        ShownRows = rows;
        Show();
    }

    /// <summary>The columns, in order.</summary>
    public IReadOnlyList<ResultColumnViewModel> Columns { get; }

    /// <summary>How wide every column is together, with the table's margins.</summary>
    public double TotalWidth { get; }

    /// <summary>The rows drawn, in the order shown: every row shown, or the first of them when the table draws only so many.</summary>
    public ObservableCollection<ResultRowViewModel> Rows { get; } = [];

    /// <summary>The rows shown, as text, in the order shown: what a copy or a save takes.</summary>
    public IReadOnlyList<IReadOnlyList<string>> ShownRows { get; private set; }

    /// <summary>The column names.</summary>
    public IReadOnlyList<string> ColumnNames { get; }

    /// <summary>Whether any row leads to a page.</summary>
    public bool HasLinks { get; }

    /// <summary>Where the rows lead, as the step named it, such as Defender; null when it named no place.</summary>
    public string? LinksTo { get; init; }

    /// <summary>The words on the button that opens the row chosen, such as Open in Defender.</summary>
    public string OpenText => LinksTo is { } place ? AppTexts.ResultsOpenIn.Format(new TextValue("place", place)) : AppTexts.ResultsOpenRow.Format();

    /// <summary>What a screen reader calls that button: its words, and that it opens the browser.</summary>
    public string OpenName => AppTexts.ResultsLeaves.Format(new TextValue("action", OpenText));

    /// <summary>The words typed in the find box.</summary>
    [ObservableProperty]
    public partial string Find { get; set; } = string.Empty;

    /// <summary>How many rows are shown of how many, or empty when all are.</summary>
    [ObservableProperty]
    public partial string ShownText { get; private set; } = string.Empty;

    /// <summary>That only the first rows shown are drawn, and how to get every one; empty when every one is drawn.</summary>
    [ObservableProperty]
    public partial string MoreRowsText { get; private set; } = string.Empty;

    /// <summary>A cell of the row chosen, which the button beside the table opens; null when no row is chosen.</summary>
    [ObservableProperty]
    public partial ResultCell? Chosen { get; private set; }

    /// <summary>
    /// Chooses the row a cell is in, as a click on the cell or the keyboard's focus on it does, when
    /// the rows lead to pages: a table whose rows lead nowhere has no button to open the row chosen,
    /// so no row is chosen in it.
    /// </summary>
    /// <param name="cell">The cell; null, or one not drawn now, chooses no row.</param>
    public void Choose(ResultCell? cell)
    {
        ResultRowViewModel? chosen = cell is null || !HasLinks ? null : Rows.FirstOrDefault(row => row.Cells.Any(each => ReferenceEquals(each, cell)));
        foreach (ResultRowViewModel row in Rows)
        {
            row.IsChosen = ReferenceEquals(row, chosen);
        }

        Chosen = chosen is null ? null : cell;
    }

    partial void OnFindChanged(string value) => Show();

    // A click on the column sorted by turns it round; a click on another sorts by that one, smallest first.
    [RelayCommand]
    private void SortBy(ResultColumnViewModel? column)
    {
        if (column is null)
        {
            return;
        }

        SortWay way = column.Sort == SortWay.Up ? SortWay.Down : SortWay.Up;
        foreach (ResultColumnViewModel other in Columns)
        {
            other.Sort = SortWay.None;
        }

        column.Sort = way;
        Show();
    }

    private void Show()
    {
        string[] words = Find.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<int> found = Enumerable.Range(0, rows.Count).Where(row => words.All(word => rows[row].Any(cell => cell.Contains(word, StringComparison.OrdinalIgnoreCase))));
        if (Columns.FirstOrDefault(column => column.Sort != SortWay.None) is { } sorted)
        {
            IComparer<string> order = Numeric(sorted.Index) ? NumberOrder.Instance : StringComparer.OrdinalIgnoreCase;
            found = sorted.Sort == SortWay.Up ? found.OrderBy(row => Text(row, sorted.Index), order) : found.OrderByDescending(row => Text(row, sorted.Index), order);
        }

        int[] shown = [.. found];
        ShownRows = [.. shown.Select(row => rows[row])];
        Chosen = null;
        Rows.Clear();
        foreach (int row in mostDrawn > 0 ? shown.Take(mostDrawn) : shown)
        {
            Uri? link = links.Count > 0 ? links[row] : null;
            Rows.Add(new ResultRowViewModel([.. Columns.Select(column => Cell(row, column, link))], link));
        }

        ShownText = shown.Length == rows.Count ? string.Empty : AppTexts.ResultsShown.Format(new TextValue("shown", shown.Length), new TextValue("count", rows.Count));
        MoreRowsText = Rows.Count == shown.Length ? string.Empty : AppTexts.ResultsFirst.Format(new TextValue("shown", Rows.Count), new TextValue("count", shown.Length));
        OnPropertyChanged(nameof(ShownRows));
    }

    private ResultCell Cell(int row, ResultColumnViewModel column, Uri? link)
    {
        string text = Text(row, column.Index);
        string shown = TimeCells.Shown(text, zone);
        return new ResultCell(text, column.Width, column.Index)
        {
            Shown = shown,
            Spoken = AppTexts.SpokenFact.Format(new TextValue("label", column.Name), new TextValue("value", shown)),
            Link = link,
        };
    }

    // A row a service gave short of a value is drawn with an empty cell.
    private string Text(int row, int column) => column < rows[row].Count ? rows[row][column] : string.Empty;

    // A column is sorted as numbers when every cell in it that holds something is one.
    private bool Numeric(int index) =>
        Enumerable.Range(0, rows.Count).Any(row => Text(row, index).Length > 0)
        && Enumerable.Range(0, rows.Count).All(row => Text(row, index).Length == 0 || double.TryParse(Text(row, index), NumberStyles.Float, CultureInfo.InvariantCulture, out _));

    private double WidthOf(string name, int index)
    {
        int longest = name.Length;
        for (int row = 0; row < Math.Min(rows.Count, RowsMeasured); row++)
        {
            longest = Math.Max(longest, Text(row, index).Length);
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
