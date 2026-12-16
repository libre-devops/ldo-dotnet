using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>One event on a device's timeline.</summary>
/// <param name="Time">When it happened, or null when the row gave no time.</param>
/// <param name="Kind">Its kind's name: process, network, file, registry, logon, image-load, other or alert.</param>
/// <param name="Action">Its ActionType; for an alert, its severity.</param>
/// <param name="Detail">What a person reads first: a command line, a connection, a path, an alert's title.</param>
/// <param name="Account">The account behind it.</param>
/// <param name="Process">The process that did it.</param>
/// <param name="DeviceName">The device's name.</param>
/// <param name="DeviceId">The device's id.</param>
/// <param name="Id">The event's ReportId, or the alert's id.</param>
public sealed record TimelineEvent(
    DateTimeOffset? Time,
    string Kind,
    string Action,
    string Detail,
    string Account,
    string Process,
    string DeviceName,
    string DeviceId,
    string Id);

/// <summary>A device's events, newest first, as one query found them.</summary>
/// <param name="Device">The device asked for.</param>
/// <param name="Events">The events.</param>
/// <param name="Limit">The most the query asked for.</param>
public sealed record DeviceTimeline(string Device, IReadOnlyList<TimelineEvent> Events, int Limit)
{
    /// <summary>Whether the query stopped at its limit, so older events in the window are left out.</summary>
    public bool Truncated => Events.Count >= Limit;

    /// <summary>Each device the events came from, by name and id: more than one when devices share the name (a rebuilt server keeps its name and gets a new id).</summary>
    public IReadOnlyList<string> Devices =>
        [.. Events.Select(found => $"{found.DeviceName} ({found.DeviceId})").Distinct(StringComparer.Ordinal)];
}

/// <summary>
/// A device's timeline, from Advanced Hunting, as <c>ldo xdr timeline</c> reads it. Defender has no
/// API for the portal's device timeline, but the events behind it are in Advanced Hunting's device
/// tables, so this is one query over them for one device and one window, the newest first.
/// Advanced Hunting keeps 30 days, and every query counts against the tenant's hunting quota.
/// </summary>
/// <param name="hunts">Runs the query, through Graph's hunting API, which has the alert tables too.</param>
/// <param name="clock">The time now, which the window counts back from.</param>
public sealed class TimelineReader(IHuntRunner hunts, TimeProvider clock)
{
    /// <summary>How far back Advanced Hunting keeps device events.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    /// <summary>The events asked for: the newest this many.</summary>
    public const int Limit = 1000;

    /// <summary>The most rows one hunting query returns.</summary>
    public const int MostEvents = 100_000;

    /// <summary>
    /// The KQL for a device's events from a time on: the newest <paramref name="limit"/> of the kinds
    /// asked for, each shaped to the same columns. The query is fixed text around values checked
    /// first: the device's name (a host name), the kinds (from <see cref="TimelineKind.All"/>), the
    /// time and the limit. Nothing else typed reaches it.
    /// </summary>
    /// <param name="device">The device: its FQDN, or its host name.</param>
    /// <param name="since">The start of the window.</param>
    /// <param name="kinds">The kinds of event, at least one.</param>
    /// <param name="limit">The most events.</param>
    /// <returns>The KQL.</returns>
    /// <exception cref="InputException">The name is not a device name, or no kind is asked for.</exception>
    public static string Query(string device, DateTimeOffset since, IReadOnlyCollection<TimelineKind> kinds, int limit = Limit)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, MostEvents);
        string name = MachineNames.Host(device);
        List<TimelineKind> chosen = [.. TimelineKind.All.Where(kinds.Contains)];
        if (chosen.Count == 0)
        {
            throw new InputException(CloudTexts.TimelineNoKinds.With(), CloudTexts.TimelineNoKindsHint.With());
        }

        // Upper-case, as Defender keeps many names; in~ and startswith ignore case either way.
        // Each name has passed the host name check: nothing in it can close the string.
        IReadOnlyList<string> names = MachineNames.Candidates(name);
        string list = "[" + string.Join(", ", names.Select(candidate => $"\"{candidate.ToUpperInvariant()}\"")) + "]";
        string where = $"| where Timestamp >= {KqlTime(since)}\n    | where {DeviceFilter(name)}";
        List<string> lines = [$"let device = dynamic({list});"];
        lines.AddRange(chosen.Select(kind => $"let {LetName(kind)} = {Part(kind, where)};"));
        lines.Add("union " + string.Join(", ", chosen.Select(LetName)));
        lines.Add($"| top {limit.ToString(CultureInfo.InvariantCulture)} by Timestamp desc");
        return string.Join('\n', lines);
    }

    /// <summary>A device's events over a window counted back from now, the newest first.</summary>
    /// <param name="device">The device: its FQDN, or its host name.</param>
    /// <param name="window">How far back, at most 30 days.</param>
    /// <param name="kinds">The kinds of event, at least one.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The timeline.</returns>
    /// <exception cref="InputException">The name is not a device name, or no kind is asked for.</exception>
    public async Task<DeviceTimeline> ReadAsync(string device, TimeSpan window, IReadOnlyCollection<TimelineKind> kinds, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(window, Retention);
        string query = Query(device, clock.GetUtcNow() - window, kinds);

        // The query filters by time itself; Graph's default 30 days covers any window here.
        HuntResult result = await hunts.RunAsync(query, HuntWindow.LastMonth, cancellationToken).ConfigureAwait(false);
        return Read(device, result);
    }

    /// <summary>A query's result as a timeline, the newest first.</summary>
    /// <param name="device">The device asked for.</param>
    /// <param name="result">What the query gave.</param>
    /// <param name="limit">The most it asked for.</param>
    /// <returns>The timeline.</returns>
    public static DeviceTimeline Read(string device, HuntResult result, int limit = Limit)
    {
        ArgumentNullException.ThrowIfNull(result);
        List<TimelineEvent> events = [.. result.Rows.Select(row => Event(result.Columns, row))];
        return new DeviceTimeline(device, [.. events.OrderByDescending(found => found.Time ?? DateTimeOffset.MinValue)], limit);
    }

    private static TimelineEvent Event(IReadOnlyList<string> columns, IReadOnlyList<string> cells)
    {
        string Cell(string column)
        {
            int index = -1;
            for (int at = 0; at < columns.Count; at++)
            {
                if (string.Equals(columns[at], column, StringComparison.Ordinal))
                {
                    index = at;
                    break;
                }
            }

            return index >= 0 && index < cells.Count ? cells[index] ?? string.Empty : string.Empty;
        }

        DateTimeOffset? time = DateTimeOffset.TryParse(Cell("Timestamp"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset at) ? at : null;
        return new TimelineEvent(time, Cell("Type"), Cell("ActionType"), Cell("Detail"), Cell("Account"), Cell("Process"), Cell("DeviceName"), Cell("DeviceId"), Cell("Id"));
    }

    // Rows from the device, by the names in the query's list. A host name on its own also finds the
    // device by its first label (web01 finds web01.corp.example), never a longer name (web010).
    private static string DeviceFilter(string name) =>
        name.Contains('.', StringComparison.Ordinal)
            ? "DeviceName in~ (device)"
            : $"DeviceName in~ (device) or DeviceName startswith \"{name.ToUpperInvariant()}.\"";

    private static string Part(TimelineKind kind, string where)
    {
        if (kind.Table is null)
        {
            // An alert's evidence is a row per entity: the first one on this device dates it.
            return $"AlertEvidence\n    {where}\n"
                + "    | summarize Timestamp = min(Timestamp) by AlertId, DeviceName, DeviceId\n"
                + "    | join kind=leftouter (AlertInfo | summarize arg_max(Timestamp, Title, Severity) by AlertId) on AlertId\n"
                + "    | project Timestamp, Type = \"alert\", ActionType = Severity, Detail = Title, Account = \"\", Process = \"\", DeviceName, DeviceId, Id = AlertId";
        }

        return $"{kind.Table}\n    {where}\n"
            + $"    | project Timestamp, Type = \"{kind.Key}\", ActionType, Detail = {kind.Detail},\n"
            + $"        Account = {kind.Account}, Process = InitiatingProcessFileName,\n"
            + "        DeviceName, DeviceId, Id = tostring(ReportId)";
    }

    private static string LetName(TimelineKind kind) => kind.Key.Replace('-', '_') + "_events";

    private static string KqlTime(DateTimeOffset moment) =>
        "datetime(" + moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) + ")";
}
