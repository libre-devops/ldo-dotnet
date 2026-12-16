using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>One device's record in Defender for Endpoint. A device can have several, stale ones among them.</summary>
/// <param name="Id">Its Defender id: 40 hex characters.</param>
/// <param name="Name">Its name as Defender knows it, often the FQDN.</param>
/// <param name="Health">Its sensor's health: Active, Inactive, ImpairedCommunication, NoSensorData, NoSensorDataImpairedCommunication or Unknown.</param>
/// <param name="Onboarding">Whether it is onboarded: onboarded, CanBeOnboarded, Unsupported or InsufficientInfo.</param>
/// <param name="LastSeen">When its last full report came, or null. Not the portal's last seen, which counts any report.</param>
/// <param name="FirstSeen">When it was first seen, or null.</param>
/// <param name="OsPlatform">Its operating system.</param>
/// <param name="OsVersion">Its operating system's version, such as 24H2.</param>
/// <param name="OsBuild">Its operating system's build, or null.</param>
/// <param name="Tags">Its machine tags.</param>
/// <param name="RiskScore">Defender's risk score: None, Informational, Low, Medium or High.</param>
/// <param name="Exposure">Its exposure level: None, Low, Medium or High.</param>
/// <param name="LastIp">The last address on its own network card.</param>
/// <param name="ExternalIp">The last address it reached the internet through.</param>
/// <param name="EntraDeviceId">Its Entra device id, when joined.</param>
/// <param name="DeviceGroup">The Defender device group it falls in; UnassignedGroup when none.</param>
/// <param name="Value">What it is worth: Normal, Low or High.</param>
public sealed record Machine(
    string Id,
    string Name,
    string Health,
    string Onboarding,
    DateTimeOffset? LastSeen,
    DateTimeOffset? FirstSeen,
    string OsPlatform,
    string OsVersion,
    long? OsBuild,
    IReadOnlyList<string> Tags,
    string RiskScore,
    string Exposure,
    string LastIp,
    string ExternalIp,
    string EntraDeviceId,
    string DeviceGroup,
    string Value)
{
    /// <summary>A machine as Defender for Endpoint gives it.</summary>
    /// <param name="item">The JSON.</param>
    /// <returns>The machine.</returns>
    public static Machine Read(JsonElement item) =>
        new(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "computerDnsName"),
            JsonFields.Text(item, "healthStatus"),
            Either(item, "onboardingStatus", "onboardingstatus"),
            JsonFields.When(item, "lastSeen"),
            JsonFields.When(item, "firstSeen"),
            JsonFields.Text(item, "osPlatform"),
            JsonFields.Text(item, "version"),
            JsonFields.Number(item, "osBuild") is { } build ? (long)build : null,
            [.. JsonFields.Items(item, "machineTags").Where(tag => tag.ValueKind == JsonValueKind.String).Select(tag => tag.GetString() ?? string.Empty)],
            JsonFields.Text(item, "riskScore"),
            JsonFields.Text(item, "exposureLevel"),
            JsonFields.Text(item, "lastIpAddress"),
            JsonFields.Text(item, "lastExternalIpAddress"),
            JsonFields.Text(item, "aadDeviceId"),
            JsonFields.Text(item, "rbacGroupName"),
            JsonFields.Text(item, "deviceValue"));

    // Microsoft's reference spells it both ways.
    private static string Either(JsonElement item, string name, string other) =>
        JsonFields.Text(item, name) is { Length: > 0 } text ? text : JsonFields.Text(item, other);
}

/// <summary>What looking a device up by name found.</summary>
/// <param name="Asked">The name as given.</param>
/// <param name="Matched">The name it was found by, or null when it was not found.</param>
/// <param name="Records">Its records, the one seen last first.</param>
public sealed record MachineLookup(string Asked, string? Matched, IReadOnlyList<Machine> Records)
{
    /// <summary>Whether any record was found.</summary>
    public bool Found => Records.Count > 0;

    /// <summary>The record seen last, or null.</summary>
    public Machine? Newest => Found ? Records[0] : null;

    /// <summary>Whether more than one record has the name: older ones are usually stale.</summary>
    public bool HasDuplicates => Records.Count > 1;
}
