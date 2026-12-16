using System.Globalization;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Devices;

/// <summary>
/// One device's Defender Antivirus versions, as Advanced Hunting last saw them, as
/// <c>ldo devices av-signature</c> reads them.
/// </summary>
/// <param name="Query">The name asked for.</param>
/// <param name="Found">Whether Advanced Hunting had anything for it.</param>
/// <param name="DeviceName">The device's name, as Defender has it.</param>
/// <param name="Signature">The signature version, or empty.</param>
/// <param name="Engine">The engine version, or empty.</param>
/// <param name="Platform">The platform version, or empty.</param>
/// <param name="Mode">active, passive, EDR block, or what Defender said.</param>
/// <param name="UpToDate">Defender's own check that the signatures are current, or null when it does not apply or has not run.</param>
/// <param name="Reported">When the device last reported them.</param>
public sealed record AntivirusStatus(string Query, bool Found, string DeviceName, string Signature, string Engine, string Platform, string Mode, bool? UpToDate, DateTimeOffset? Reported)
{
    /// <summary>A name Advanced Hunting had nothing for.</summary>
    /// <param name="query">The name asked for.</param>
    /// <returns>The status.</returns>
    public static AntivirusStatus NotFound(string query) => new(query, false, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, null, null);

    /// <summary>Whether the signature is older than a version, or not known.</summary>
    /// <param name="minimum">The version, checked.</param>
    /// <returns>Whether it is.</returns>
    public bool OlderThan(string minimum) =>
        Signature.Length == 0 || AntivirusVersions.Compare(Signature, minimum) < 0;
}

/// <summary>Antivirus versions, compared a number at a time: 1.419.123.0 is newer than 1.42.0.0.</summary>
public static partial class AntivirusVersions
{
    /// <summary>A version as typed, checked: up to four numbers split by dots, such as 1.419.0.0.</summary>
    /// <param name="typed">The version.</param>
    /// <returns>It, trimmed.</returns>
    /// <exception cref="InputException">It is not a version.</exception>
    public static string Require(string typed)
    {
        string version = (typed ?? string.Empty).Trim();
        return Pattern().IsMatch(version)
            ? version
            : throw new InputException(CloudTexts.AntivirusVersionBad.With(new TextValue("version", typed ?? string.Empty)));
    }

    /// <summary>Compares two versions a number at a time, a missing number counting as 0.</summary>
    /// <param name="left">One version.</param>
    /// <param name="right">The other.</param>
    /// <returns>Below 0 when the first is older, 0 when they are the same, above 0 when it is newer.</returns>
    public static int Compare(string left, string right)
    {
        long[] first = Numbers(left);
        long[] second = Numbers(right);
        for (int index = 0; index < Math.Max(first.Length, second.Length); index++)
        {
            int order = (index < first.Length ? first[index] : 0).CompareTo(index < second.Length ? second[index] : 0);
            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }

    // The numbers in a version; anything that is not a digit splits them.
    private static long[] Numbers(string version) =>
        [.. Digits().Matches(version ?? string.Empty).Select(match => long.TryParse(match.Value, NumberStyles.None, CultureInfo.InvariantCulture, out long number) ? number : long.MaxValue)];

    [GeneratedRegex(@"\A[0-9]{1,9}(\.[0-9]{1,9}){0,3}\z")]
    private static partial Regex Pattern();

    [GeneratedRegex("[0-9]+")]
    private static partial Regex Digits();
}

/// <summary>
/// Reads devices' antivirus versions with one Advanced Hunting query, as
/// <c>ldo devices av-signature</c> does: DeviceTvmInfoGathering holds what each device last reported,
/// and DeviceTvmSecureConfigurationAssessment holds Defender's check that its signatures are current
/// (scid-2011). It only reads.
/// </summary>
/// <param name="hunts">Runs the query.</param>
public sealed class AntivirusReader(IHuntRunner hunts)
{
    /// <summary>The check that the signatures are current.</summary>
    public const string UpToDateCheck = "scid-2011";

    private const string Template = """
        let wanted = dynamic({names});
        let versions = DeviceTvmInfoGathering
        | where DeviceName in~ (wanted) or tostring(split(DeviceName, ".")[0]) in~ (wanted)
        | summarize arg_max(Timestamp, DeviceName, OSPlatform, AdditionalFields) by DeviceId
        | extend Fields = todynamic(AdditionalFields)
        | project DeviceId, DeviceName, OSPlatform, Reported = Timestamp,
            AvSignatureVersion = tostring(Fields.AvSignatureVersion),
            AvEngineVersion = tostring(Fields.AvEngineVersion),
            AvPlatformVersion = tostring(Fields.AvPlatformVersion),
            AvMode = tostring(Fields.AvMode);
        let freshness = DeviceTvmSecureConfigurationAssessment
        | where ConfigurationId == "{check}"
        | where DeviceName in~ (wanted) or tostring(split(DeviceName, ".")[0]) in~ (wanted)
        | summarize arg_max(Timestamp, IsCompliant, IsApplicable) by DeviceId
        | project DeviceId, SignatureUpToDate = iff(IsApplicable, IsCompliant, bool(null));
        versions
        | join kind=leftouter freshness on DeviceId
        | project-away DeviceId1
        | order by DeviceName asc
        """;

    /// <summary>The query for some devices: each name's FQDN and short name are both looked for.</summary>
    /// <param name="names">The devices' names.</param>
    /// <returns>The KQL.</returns>
    /// <exception cref="InputException">A name is not a device name.</exception>
    public static string Query(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        HashSet<string> seen = new(StringComparer.Ordinal);
        List<string> wanted = [];
        foreach (string name in names)
        {
            // Upper-case, as Defender keeps many names; in~ ignores case either way.
            wanted.AddRange(MachineNames.Candidates(name).Select(candidate => candidate.ToUpperInvariant()).Where(seen.Add));
        }

        // Each name has passed the host name check, so holds only letters, digits, dots and
        // hyphens: nothing in it can close the string or the list.
        string list = "[" + string.Join(',', wanted.Select(name => $"\"{name}\"")) + "]";
        return Template
            .Replace("{names}", list, StringComparison.Ordinal)
            .Replace("{check}", UpToDateCheck, StringComparison.Ordinal);
    }

    /// <summary>Each name's versions, in the order asked: a name several devices share gives the newest report.</summary>
    /// <param name="names">The devices' names.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>One status a name.</returns>
    /// <exception cref="InputException">A name is not a device name.</exception>
    public async Task<IReadOnlyList<AntivirusStatus>> ReadAsync(IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        string query = Query(names);
        HuntResult result = await hunts.RunAsync(query, HuntWindow.LastMonth, cancellationToken).ConfigureAwait(false);
        return Statuses(names, result);
    }

    /// <summary>Matches a result's rows to the names asked, on the FQDN or the short name.</summary>
    /// <param name="names">The names asked.</param>
    /// <param name="result">What the query gave.</param>
    /// <returns>One status a name, in order.</returns>
    public static IReadOnlyList<AntivirusStatus> Statuses(IReadOnlyList<string> names, HuntResult result)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(result);
        List<Dictionary<string, string>> rows = [.. result.Rows.Select(row => Row(result.Columns, row))];
        List<AntivirusStatus> statuses = [];
        foreach (string name in names)
        {
            string full = MachineNames.Host(name);
            string first = MachineNames.FirstLabel(full);
            AntivirusStatus? newest = rows
                .Where(row => Matches(row["DeviceName"], full, first))
                .Select(row => Status(name, row))
                .OrderByDescending(status => status.Reported ?? DateTimeOffset.MinValue)
                .FirstOrDefault();
            statuses.Add(newest ?? AntivirusStatus.NotFound(name));
        }

        return statuses;
    }

    /// <summary>A mode as Defender numbers it, in words: 0 active, 1 passive, 4 EDR block; any other as it came.</summary>
    /// <param name="value">The number, as text.</param>
    /// <returns>The words.</returns>
    public static string Mode(string value)
    {
        string number = (value ?? string.Empty).Trim();
        return number switch
        {
            "0" => CloudTexts.AntivirusModeActive.Format(),
            "1" => CloudTexts.AntivirusModePassive.Format(),
            "4" => CloudTexts.AntivirusModeEdrBlock.Format(),
            _ => number,
        };
    }

    private static bool Matches(string deviceName, string full, string first) =>
        string.Equals(deviceName, full, StringComparison.OrdinalIgnoreCase)
        || string.Equals(deviceName, first, StringComparison.OrdinalIgnoreCase)
        || string.Equals(MachineNames.FirstLabel(deviceName), first, StringComparison.OrdinalIgnoreCase);

    private static Dictionary<string, string> Row(IReadOnlyList<string> columns, IReadOnlyList<string> cells)
    {
        Dictionary<string, string> row = new(StringComparer.Ordinal)
        {
            ["DeviceName"] = string.Empty,
        };
        for (int index = 0; index < columns.Count && index < cells.Count; index++)
        {
            row[columns[index]] = cells[index];
        }

        return row;
    }

    private static AntivirusStatus Status(string query, Dictionary<string, string> row)
    {
        string Cell(string column) => row.GetValueOrDefault(column) ?? string.Empty;
        bool? upToDate = Cell("SignatureUpToDate").ToUpperInvariant() switch
        {
            "TRUE" => true,
            "FALSE" => false,
            _ => null,
        };
        DateTimeOffset? reported = DateTimeOffset.TryParse(Cell("Reported"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset when) ? when : null;
        return new AntivirusStatus(query, true, Cell("DeviceName"), Cell("AvSignatureVersion"), Cell("AvEngineVersion"), Cell("AvPlatformVersion"), Mode(Cell("AvMode")), upToDate, reported);
    }
}
