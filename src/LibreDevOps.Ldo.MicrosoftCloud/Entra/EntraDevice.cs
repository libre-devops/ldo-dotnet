using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>A device object in Entra ID.</summary>
/// <param name="Id">Its object id, which goes in a path.</param>
/// <param name="Name">Its display name.</param>
/// <param name="DeviceId">Its device id, which Defender and Intune link to.</param>
/// <param name="OperatingSystem">Its operating system.</param>
/// <param name="OsVersion">Its operating system's version.</param>
/// <param name="Enabled">Whether it is enabled, when said.</param>
/// <param name="TrustType">How it is joined: AzureAd, ServerAd or Workplace.</param>
/// <param name="LastSignIn">When it last signed in, roughly.</param>
public sealed record EntraDevice(
    string Id,
    string Name,
    string DeviceId,
    string OperatingSystem,
    string OsVersion,
    bool? Enabled,
    string TrustType,
    DateTimeOffset? LastSignIn)
{
    /// <summary>The fields read.</summary>
    public const string Select = "id,displayName,deviceId,operatingSystem,operatingSystemVersion,accountEnabled,trustType,approximateLastSignInDateTime";

    /// <summary>A device as Graph sends it.</summary>
    /// <param name="item">The device's JSON.</param>
    /// <returns>The device.</returns>
    public static EntraDevice Read(JsonElement item) =>
        new(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "displayName"),
            JsonFields.Text(item, "deviceId"),
            JsonFields.Text(item, "operatingSystem"),
            JsonFields.Text(item, "operatingSystemVersion"),
            JsonFields.Flag(item, "accountEnabled"),
            JsonFields.Text(item, "trustType"),
            JsonFields.When(item, "approximateLastSignInDateTime"));
}

/// <summary>A group in Entra ID that a device is in.</summary>
/// <param name="Id">Its object id.</param>
/// <param name="Name">Its display name.</param>
/// <param name="IsDynamic">Whether its members come from a rule.</param>
public sealed record EntraGroup(string Id, string Name, bool IsDynamic)
{
    /// <summary>A group as Graph sends it.</summary>
    /// <param name="item">The group's JSON.</param>
    /// <returns>The group.</returns>
    public static EntraGroup Read(JsonElement item) =>
        new(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "displayName"),
            JsonFields.Items(item, "groupTypes").Any(type => type.ValueKind == JsonValueKind.String && type.GetString() == "DynamicMembership"));
}
