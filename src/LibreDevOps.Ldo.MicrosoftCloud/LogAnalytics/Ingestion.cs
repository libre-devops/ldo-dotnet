using System.Globalization;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

/// <summary>
/// One table's ingestion over a window, as the workspace's Usage table counts it: when it last
/// received data (to the hour), how much it received, how much of that is billable, and the
/// solutions that send it.
/// </summary>
/// <param name="Table">The table (Usage's DataType).</param>
/// <param name="LastData">When it last received data, or null when that is not known.</param>
/// <param name="Gigabytes">How much it received, in gigabytes of 1000 MB.</param>
/// <param name="BillableGigabytes">How much of that is billable.</param>
/// <param name="Solutions">The solutions that send it.</param>
public sealed record TableIngestion(string Table, DateTimeOffset? LastData, double Gigabytes, double BillableGigabytes, IReadOnlyList<string> Solutions)
{
    /// <summary>How long since the table last received data, or null when that is not known.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>How long, never less than nothing.</returns>
    public TimeSpan? QuietFor(DateTimeOffset now) => LastData is { } last ? (now > last ? now - last : TimeSpan.Zero) : null;

    /// <summary>Whether the table has received nothing for longer than <paramref name="after"/>.</summary>
    /// <param name="now">The time now.</param>
    /// <param name="after">How long makes a table quiet.</param>
    /// <returns>Whether it is quiet.</returns>
    public bool Quiet(DateTimeOffset now, TimeSpan after) => QuietFor(now) is { } silence && silence > after;
}

/// <summary>
/// Which tables a workspace is receiving, as <c>ldo logs ingestion</c> reads it: from the
/// workspace's Usage table, which holds one record for each table for each hour something
/// arrived. That makes it cheap to ask, since it never reads the tables themselves, and accurate
/// to the hour. It also means a table that received nothing in the whole window is not listed,
/// since nothing says it exists (so the window is 30 days unless told otherwise, long enough for
/// a table that went quiet last week to show, as quiet), and that Usage arrives a little behind,
/// so a table quiet for less than a couple of hours is no sign of anything.
/// </summary>
public static class Ingestion
{
    /// <summary>How far back to look unless told otherwise.</summary>
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromDays(30);

    /// <summary>How long without data makes a table quiet unless told otherwise.</summary>
    public static readonly TimeSpan DefaultQuietAfter = TimeSpan.FromHours(24);

    /// <summary>The furthest back: Usage keeps what the workspace keeps, two years at most.</summary>
    public static readonly TimeSpan MaxWindow = TimeSpan.FromDays(730);

    /// <summary>The KQL: each table's last data and its size over the window, in whole hours, largest first.</summary>
    /// <param name="window">How far back to look, from an hour to two years.</param>
    /// <returns>The query.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The window is under an hour or over two years.</exception>
    public static string Query(TimeSpan window)
    {
        int hours = (int)Math.Floor(window.TotalHours);
        ArgumentOutOfRangeException.ThrowIfLessThan(hours, 1, nameof(window));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(window, MaxWindow, nameof(window));
        return $"""
            Usage
            | where TimeGenerated > ago({hours.ToString(CultureInfo.InvariantCulture)}h)
            | summarize LastData = max(EndTime), Megabytes = sum(Quantity),
                BillableMegabytes = sumif(Quantity, IsBillable == true),
                Solutions = strcat_array(make_set(Solution, 10), ", ")
                by DataType
            | order by Megabytes desc
            """;
    }

    /// <summary>The result of <see cref="Query"/>, one entry for each table, as the service ordered them.</summary>
    /// <param name="result">What the query gave.</param>
    /// <returns>The tables.</returns>
    public static IReadOnlyList<TableIngestion> Read(HuntResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Func<IReadOnlyList<string>, string> table = Cell(result, "DataType");
        Func<IReadOnlyList<string>, string> lastData = Cell(result, "LastData");
        Func<IReadOnlyList<string>, string> megabytes = Cell(result, "Megabytes");
        Func<IReadOnlyList<string>, string> billable = Cell(result, "BillableMegabytes");
        Func<IReadOnlyList<string>, string> solutions = Cell(result, "Solutions");
        List<TableIngestion> tables = [];
        foreach (IReadOnlyList<string> row in result.Rows)
        {
            if (table(row).Length == 0)
            {
                continue;
            }

            tables.Add(new TableIngestion(
                table(row),
                When(lastData(row)),
                Number(megabytes(row)) / 1000,
                Number(billable(row)) / 1000,
                [.. solutions(row).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)]));
        }

        return tables;
    }

    /// <summary>Quiet tables first, the longest quiet first; then the rest, largest first.</summary>
    /// <param name="tables">The tables.</param>
    /// <param name="now">The time now.</param>
    /// <param name="after">How long makes a table quiet.</param>
    /// <returns>The tables in that order.</returns>
    public static IReadOnlyList<TableIngestion> ByQuietest(IEnumerable<TableIngestion> tables, DateTimeOffset now, TimeSpan after)
    {
        List<TableIngestion> listed = [.. tables];
        IEnumerable<TableIngestion> quiet = listed.Where(table => table.Quiet(now, after)).OrderBy(table => table.LastData);
        IEnumerable<TableIngestion> rest = listed.Where(table => !table.Quiet(now, after)).OrderByDescending(table => table.Gigabytes);
        return [.. quiet, .. rest];
    }

    // A column's cell in a row, found by name; nothing when the result has no such column.
    private static Func<IReadOnlyList<string>, string> Cell(HuntResult result, string column)
    {
        int index = -1;
        for (int at = 0; at < result.Columns.Count; at++)
        {
            if (string.Equals(result.Columns[at], column, StringComparison.OrdinalIgnoreCase))
            {
                index = at;
                break;
            }
        }

        return row => index >= 0 && index < row.Count ? row[index] : string.Empty;
    }

    private static DateTimeOffset? When(string text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset when) ? when.ToUniversalTime() : null;

    private static double Number(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number) ? number : 0;
}
