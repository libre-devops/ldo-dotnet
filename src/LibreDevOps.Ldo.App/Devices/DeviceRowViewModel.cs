using System.Globalization;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Devices;

/// <summary>One device on the Devices page: a name looked up, or a device not seen lately, and everything its details show.</summary>
public sealed class DeviceRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    private const string Dash = "-";

    /// <summary>A name looked up: its record seen last, or a row saying it is not in Defender.</summary>
    /// <param name="lookup">What the lookup found.</param>
    /// <param name="now">The moment to count how long ago from.</param>
    /// <param name="zone">The person's time zone, for the times in the details.</param>
    public DeviceRowViewModel(MachineLookup lookup, DateTimeOffset now, TimeZoneInfo zone)
        : this(lookup?.Newest, lookup?.Records ?? [], lookup?.Asked ?? string.Empty, now, zone)
    {
    }

    /// <summary>A device not seen lately.</summary>
    /// <param name="machine">Its record.</param>
    /// <param name="now">The moment to count how long ago from.</param>
    /// <param name="zone">The person's time zone, for the times in the details.</param>
    public DeviceRowViewModel(Machine machine, DateTimeOffset now, TimeZoneInfo zone)
        : this(machine, machine is null ? [] : [machine], machine?.Name ?? string.Empty, now, zone)
    {
    }

    private DeviceRowViewModel(Machine? machine, IReadOnlyList<Machine> records, string asked, DateTimeOffset now, TimeZoneInfo zone)
    {
        Machine = machine;
        Asked = asked;
        Name = machine?.Name ?? asked;
        AskedText = machine is not null && !string.Equals(machine.Name, asked, StringComparison.OrdinalIgnoreCase)
            ? AppTexts.DevicesAskedAs.Format(new TextValue("name", asked))
            : string.Empty;
        HealthText = machine is null ? AppTexts.DevicesNotFound.Format() : DeviceWords.Health(machine.Health);
        Tone = machine is null ? DeviceTone.Problem : DeviceWords.Tone(machine.Health);
        LastSeenText = machine is null ? Dash : ApprovalRowViewModel.Ago(machine.LastSeen, now);
        OsText = machine is null ? Dash : DeviceWords.Os(machine.OsPlatform, machine.OsVersion);
        GroupText = machine is { DeviceGroup.Length: > 0 } ? machine.DeviceGroup : Dash;
        RecordsText = records.Count > 1 ? AppTexts.DevicesRecords.Format(new TextValue("count", records.Count)) : string.Empty;
        Facts = machine is null ? [] : Fill(machine, zone);
        Others = [.. records.Skip(1).Select(other => AppTexts.DevicesOther.Format(
            new TextValue("health", DeviceWords.Health(other.Health)),
            new TextValue("seen", ApprovalRowViewModel.Ago(other.LastSeen, now)),
            new TextValue("id", other.Id)))];
    }

    /// <summary>The record seen last, or null when the name is not in Defender.</summary>
    public Machine? Machine { get; }

    /// <summary>What Defender has found on it, read when it is chosen, or null for a name not in Defender.</summary>
    public DeviceFindingsViewModel? Findings { get; init; }

    /// <summary>The device as Entra and Intune hold it, and what looks wrong, read when it is chosen.</summary>
    public DeviceRecordsViewModel? Records { get; init; }

    /// <summary>What keeps it chosen across a read: Defender's id, or the name asked when it is not found.</summary>
    public string Key => Machine?.Id ?? Asked;

    /// <summary>The name as asked.</summary>
    public string Asked { get; }

    /// <summary>The name Defender knows it by, or the name asked when it is not found.</summary>
    public string Name { get; }

    /// <summary>"asked as web01" when it was found by another spelling, or empty.</summary>
    public string AskedText { get; }

    /// <summary>Whether it was found.</summary>
    public bool IsFound => Machine is not null;

    /// <summary>Its sensor's health, or "Not in Defender".</summary>
    public string HealthText { get; }

    /// <summary>How its health is coloured.</summary>
    public DeviceTone Tone { get; }

    /// <summary>How long since its last full report.</summary>
    public string LastSeenText { get; }

    /// <summary>Its operating system and version.</summary>
    public string OsText { get; }

    /// <summary>Its Defender device group.</summary>
    public string GroupText { get; }

    /// <summary>"2 records" when the name has more than one, or empty.</summary>
    public string RecordsText { get; }

    /// <summary>Whether the name has more than one record.</summary>
    public bool HasOthers => Others.Count > 0;

    /// <summary>Its other records, older, one line each.</summary>
    public IReadOnlyList<string> Others { get; }

    /// <summary>Everything about its record seen last, for the details panel.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    private static List<DetailFact> Fill(Machine machine, TimeZoneInfo zone) =>
    [
        new(AppTexts.DevicesDetailsId.Format(), machine.Id),
        new(AppTexts.DevicesHealth.Format(), DeviceWords.Health(machine.Health)),
        new(AppTexts.DevicesLastSeen.Format(), When(machine.LastSeen, zone)),
        new(AppTexts.DevicesDetailsFirstSeen.Format(), When(machine.FirstSeen, zone)),
        new(AppTexts.DevicesOs.Format(), DeviceWords.Os(machine.OsPlatform, machine.OsVersion) + (machine.OsBuild is { } build ? $" ({build.ToString(CultureInfo.InvariantCulture)})" : string.Empty)),
        new(AppTexts.DevicesDetailsRisk.Format(), Or(machine.RiskScore)),
        new(AppTexts.DevicesDetailsExposure.Format(), Or(machine.Exposure)),
        new(AppTexts.DevicesDetailsValue.Format(), Or(machine.Value)),
        new(AppTexts.DevicesGroup.Format(), Or(machine.DeviceGroup)),
        new(AppTexts.DevicesDetailsTags.Format(), machine.Tags.Count > 0 ? string.Join(", ", machine.Tags) : Dash),
        new(AppTexts.DevicesDetailsAddress.Format(), Or(machine.LastIp)),
        new(AppTexts.DevicesDetailsExternal.Format(), Or(machine.ExternalIp)),
        new(AppTexts.DevicesDetailsEntra.Format(), Or(machine.EntraDeviceId)),
    ];

    private static string When(DateTimeOffset? time, TimeZoneInfo zone) =>
        time is { } at ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Dash;

    private static string Or(string value) => value.Length > 0 ? value : Dash;
}
