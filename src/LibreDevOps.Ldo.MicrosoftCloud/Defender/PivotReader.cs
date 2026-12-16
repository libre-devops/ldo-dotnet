using System.Globalization;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>One place an indicator was seen: the table and column, how many events, and when the first and the last were.</summary>
/// <param name="Indicator">The indicator, as given.</param>
/// <param name="Family">Its family: ip, sha256, sha1, md5 or user.</param>
/// <param name="Table">The table.</param>
/// <param name="Column">The column.</param>
/// <param name="Events">How many events.</param>
/// <param name="FirstSeen">When the first was, or null.</param>
/// <param name="LastSeen">When the last was, or null.</param>
public sealed record PivotSighting(string Indicator, string Family, string Table, string Column, long Events, DateTimeOffset? FirstSeen, DateTimeOffset? LastSeen);

/// <summary>
/// What a pivot found, and what it really searched: each table the tenant answered for with the
/// columns it has, the tables it does not have, the columns its tables lack (as Table.Column), and
/// the indicators seen nowhere.
/// </summary>
/// <param name="Plan">What was looked for.</param>
/// <param name="Sightings">Where they were seen.</param>
/// <param name="Searched">What was searched.</param>
/// <param name="MissingTables">The tables the tenant does not have.</param>
/// <param name="MissingColumns">The columns its tables lack.</param>
/// <param name="NotSeen">The indicators seen nowhere, as given.</param>
public sealed record PivotFound(
    PivotPlan Plan,
    IReadOnlyList<PivotSighting> Sightings,
    IReadOnlyList<PivotSearch> Searched,
    IReadOnlyList<string> MissingTables,
    IReadOnlyList<string> MissingColumns,
    IReadOnlyList<string> NotSeen)
{
    /// <summary>How many columns were searched, in every table searched.</summary>
    public int ColumnsSearched => Searched.Sum(search => search.Columns.Count + search.Lists.Count);
}

/// <summary>
/// Where an indicator has been seen, as <c>ldo xdr pivot</c> finds it: one Advanced Hunting query
/// over every Defender XDR table with a column for its kind, through Graph's hunting API. Each run
/// counts against the tenant's hunting quota.
/// </summary>
/// <param name="hunts">Runs the query.</param>
/// <param name="clock">The time now, which the window counts back from.</param>
public sealed class PivotReader(IHuntRunner hunts, TimeProvider clock)
{
    /// <summary>Looks for some values of a kind over a window counted back from now.</summary>
    /// <param name="kind">What they are.</param>
    /// <param name="values">The values as given.</param>
    /// <param name="window">How far back, at most 30 days.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>What was found and searched.</returns>
    /// <exception cref="Core.Errors.InputException">A value is not of the kind, or there are none or too many.</exception>
    public async Task<PivotFound> FindAsync(PivotKind kind, IEnumerable<string> values, TimeSpan window, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(window, TimelineReader.Retention);
        PivotPlan plan = PivotPlan.For(kind, values, DefenderTables.All, clock.GetUtcNow() - window);

        // The query filters by time itself; Graph's default 30 days covers any window here.
        HuntResult result = await hunts.RunAsync(plan.Query, HuntWindow.LastMonth, cancellationToken).ConfigureAwait(false);
        return Read(plan, result);
    }

    /// <summary>A query's result as what was found and what was searched.</summary>
    /// <param name="plan">What was looked for.</param>
    /// <param name="result">What the query gave.</param>
    /// <returns>What was found.</returns>
    public static PivotFound Read(PivotPlan plan, HuntResult result)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(result);
        List<Dictionary<string, string>> rows = [.. result.Rows.Select(row => Row(result.Columns, row))];
        Dictionary<string, HashSet<string>> has = new(StringComparer.Ordinal);
        foreach (Dictionary<string, string> row in rows.Where(row => row["Found"].Length > 0))
        {
            has[row["Table"]] = [.. row["Found"].Split(',')];
        }

        (List<PivotSearch> searched, List<string> missingTables, List<string> missingColumns) = Searched(plan.Searches, has);
        IReadOnlyList<PivotSighting> sightings = Sightings(plan.Indicators, rows);
        HashSet<string> seen = [.. sightings.Select(sighting => sighting.Indicator)];
        return new PivotFound(plan, sightings, searched, missingTables, missingColumns, [.. plan.Indicators.Select(indicator => indicator.Given).Where(given => !seen.Contains(given))]);
    }

    // What the tenant let the plan search: each table it answered for with the columns it has,
    // the tables it does not have, and the columns its tables lack.
    private static (List<PivotSearch> Searched, List<string> MissingTables, List<string> MissingColumns) Searched(
        IReadOnlyList<PivotSearch> planned, Dictionary<string, HashSet<string>> has)
    {
        List<PivotSearch> searched = [];
        List<string> missingTables = [];
        List<string> missingColumns = [];
        foreach (PivotSearch search in planned)
        {
            if (!has.TryGetValue(search.Table, out HashSet<string>? there))
            {
                missingTables.Add(search.Table);
                continue;
            }

            if (search.Time is not null && !there.Contains(search.Time))
            {
                // Without its time no row is inside the window, so nothing here was searched.
                missingColumns.Add($"{search.Table}.{search.Time}");
                continue;
            }

            string[] columns = [.. search.Columns.Where(there.Contains)];
            string[] lists = [.. search.Lists.Where(there.Contains)];
            missingColumns.AddRange(Lacking(search, there));
            if (columns.Length + lists.Length > 0)
            {
                searched.Add(search with { Columns = columns, Lists = lists });
            }
        }

        return (searched, missingTables, missingColumns);
    }

    // The columns a search's table lacks, as Table.Column. A column the table has under another
    // spelling (IpAddress for IPAddress) is not lacking: the schema holds both, since Defender and
    // a Sentinel workspace spell some differently.
    private static IEnumerable<string> Lacking(PivotSearch search, HashSet<string> there)
    {
        HashSet<string> spelt = [.. there.Select(PivotIndicators.AsciiLower)];
        return search.Columns.Concat(search.Lists)
            .Where(column => !there.Contains(column) && !spelt.Contains(PivotIndicators.AsciiLower(column)))
            .Select(column => $"{search.Table}.{column}");
    }

    // The rows that are sightings, one for each indicator, table and column: the spellings of one
    // indicator are added together. In the order the indicators were given, each indicator's
    // newest first, then by table and column.
    private static IReadOnlyList<PivotSighting> Sightings(IReadOnlyList<PivotIndicator> indicators, List<Dictionary<string, string>> rows)
    {
        Dictionary<string, PivotIndicator> bySpelling = new(StringComparer.Ordinal);
        foreach (PivotIndicator indicator in indicators)
        {
            foreach (string spelling in indicator.Searched)
            {
                bySpelling.TryAdd(spelling, indicator);
            }
        }

        Dictionary<(string, string, string), PivotSighting> merged = [];
        List<(string, string, string)> order = [];
        foreach (Dictionary<string, string> row in rows)
        {
            if (!bySpelling.TryGetValue(PivotIndicators.AsciiLower(row["Indicator"]), out PivotIndicator? indicator))
            {
                // Not a sighting: a table's answer about its columns names no indicator.
                continue;
            }

            PivotSighting sighting = new(indicator.Given, indicator.Family, row["Table"], row["Column"], Number(row["Events"]), When(row["FirstSeen"]), When(row["LastSeen"]));
            (string, string, string) key = (sighting.Indicator, sighting.Table, sighting.Column);
            if (merged.TryGetValue(key, out PivotSighting? before))
            {
                merged[key] = Together(before, sighting);
            }
            else
            {
                merged[key] = sighting;
                order.Add(key);
            }
        }

        Dictionary<string, int> position = indicators.Select((indicator, at) => (indicator.Given, at)).ToDictionary(pair => pair.Given, pair => pair.at, StringComparer.Ordinal);
        return [.. order.Select(key => merged[key])
            .OrderBy(sighting => position[sighting.Indicator])
            .ThenBy(sighting => sighting.LastSeen is null)
            .ThenByDescending(sighting => sighting.LastSeen)
            .ThenBy(sighting => sighting.Table, StringComparer.OrdinalIgnoreCase)
            .ThenBy(sighting => sighting.Column, StringComparer.OrdinalIgnoreCase)];
    }

    // Two spellings of one indicator in one column, as one sighting.
    private static PivotSighting Together(PivotSighting first, PivotSighting second)
    {
        DateTimeOffset?[] starts = [.. new[] { first.FirstSeen, second.FirstSeen }.Where(moment => moment is not null)];
        DateTimeOffset?[] ends = [.. new[] { first.LastSeen, second.LastSeen }.Where(moment => moment is not null)];
        return first with
        {
            Events = first.Events + second.Events,
            FirstSeen = starts.Length > 0 ? starts.Min() : null,
            LastSeen = ends.Length > 0 ? ends.Max() : null,
        };
    }

    private static long Number(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? (long)number : 0;

    private static DateTimeOffset? When(string text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset at) ? at : null;

    private static Dictionary<string, string> Row(IReadOnlyList<string> columns, IReadOnlyList<string> cells)
    {
        Dictionary<string, string> row = new(StringComparer.Ordinal)
        {
            ["Indicator"] = string.Empty,
            ["Table"] = string.Empty,
            ["Column"] = string.Empty,
            ["Events"] = string.Empty,
            ["FirstSeen"] = string.Empty,
            ["LastSeen"] = string.Empty,
            ["Found"] = string.Empty,
        };
        for (int at = 0; at < columns.Count && at < cells.Count; at++)
        {
            row[columns[at]] = cells[at] ?? string.Empty;
        }

        return row;
    }
}
