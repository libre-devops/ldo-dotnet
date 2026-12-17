using System.Globalization;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Pivot;

/// <summary>One place an indicator was seen, on the Pivot page, with a hunt that shows its events.</summary>
public sealed class PivotRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenSighting.Format(new TextValue("indicator", Indicator), new TextValue("table", Table), new TextValue("column", Column));

    private const string Dash = "-";

    /// <summary>Makes the row.</summary>
    /// <param name="sighting">Where it was seen.</param>
    /// <param name="indicator">The indicator, with its spellings.</param>
    /// <param name="search">The table's search, for its column of time.</param>
    /// <param name="window">How far back the pivot looked, as KQL writes it: 1d, 7d or 30d.</param>
    /// <param name="now">The time now, for how long ago.</param>
    /// <param name="zone">The time zone its times are shown in.</param>
    public PivotRowViewModel(PivotSighting sighting, PivotIndicator indicator, PivotSearch? search, string window, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(sighting);
        ArgumentNullException.ThrowIfNull(indicator);
        Sighting = sighting;
        Indicator = sighting.Indicator;
        Table = sighting.Table;
        Column = sighting.Column;
        EventsText = AppTexts.PivotEvents.FormatCount((int)Math.Min(sighting.Events, int.MaxValue));
        LastText = sighting.LastSeen is { } last ? ApprovalRowViewModel.Ago(last, now) : Dash;
        Query = HuntFor(sighting, indicator, search, window);
        Facts =
        [
            new(AppTexts.PivotIndicator.Format(), sighting.Indicator),
            new(AppTexts.PivotFactKind.Format(), PivotWords.Family(sighting.Family)),
            new(AppTexts.PivotTable.Format(), sighting.Table),
            new(AppTexts.PivotColumn.Format(), sighting.Column),
            new(AppTexts.PivotFactEvents.Format(), sighting.Events.ToString("N0", CultureInfo.InvariantCulture)),
            new(AppTexts.PivotFactFirst.Format(), When(sighting.FirstSeen, zone)),
            new(AppTexts.PivotFactLast.Format(), When(sighting.LastSeen, zone)),
        ];
    }

    /// <summary>Where it was seen.</summary>
    public PivotSighting Sighting { get; }

    /// <summary>The indicator, as given.</summary>
    public string Indicator { get; }

    /// <summary>The table.</summary>
    public string Table { get; }

    /// <summary>The column.</summary>
    public string Column { get; }

    /// <summary>How many events, in words.</summary>
    public string EventsText { get; }

    /// <summary>How long ago the last was.</summary>
    public string LastText { get; }

    /// <summary>The rest of it, for when it is chosen.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>A hunt that shows the events behind it: the table, the window, and the indicator in the column.</summary>
    public string Query { get; }

    // The indicator's spellings have been checked as an address, a hash or a user principal name,
    // and the table and column are names from the schema, so none can break out of the query.
    private static string HuntFor(PivotSighting sighting, PivotIndicator indicator, PivotSearch? search, string window)
    {
        bool several = search?.Lists.Contains(sighting.Column) == true;
        string time = search is null ? "Timestamp" : search.Time ?? string.Empty;
        List<string> lines = [sighting.Table];
        if (time.Length > 0)
        {
            lines.Add($"| where {time} >= ago({window})");
        }

        lines.Add(several
            ? $"| where tostring({sighting.Column}) has \"{indicator.Searched[0]}\""
            : $"| where {sighting.Column} in~ ({string.Join(", ", indicator.Searched.Select(spelling => $"\"{spelling}\""))})");
        if (time.Length > 0)
        {
            lines.Add($"| order by {time} desc");
        }

        lines.Add("| take 100");
        return string.Join('\n', lines);
    }

    private static string When(DateTimeOffset? time, TimeZoneInfo zone) =>
        time is { } at ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Dash;
}

/// <summary>A pivot's families in words.</summary>
internal static class PivotWords
{
    public static string Family(string family) => family switch
    {
        "ip" => AppTexts.PivotFamilyIp.Format(),
        "sha256" => "SHA-256",
        "sha1" => "SHA-1",
        "md5" => "MD5",
        _ => AppTexts.PivotFamilyUser.Format(),
    };
}
