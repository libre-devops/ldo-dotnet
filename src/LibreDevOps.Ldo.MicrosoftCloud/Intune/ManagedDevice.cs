using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Intune;

/// <summary>A device Intune manages.</summary>
/// <param name="Id">Its Intune id.</param>
/// <param name="Name">Its name.</param>
/// <param name="OperatingSystem">Its operating system.</param>
/// <param name="OsVersion">Its operating system's version.</param>
/// <param name="Compliance">Its compliance state, such as compliant, noncompliant or inGracePeriod.</param>
/// <param name="ManagementAgent">What manages it, such as mdm.</param>
/// <param name="LastSync">When it last checked in.</param>
/// <param name="Enrolled">When it was enrolled.</param>
/// <param name="EntraDeviceId">The Entra device id it is linked to, or empty.</param>
/// <param name="User">Its primary user's UPN.</param>
/// <param name="SerialNumber">Its serial number.</param>
/// <param name="Owner">Who owns it: company, personal or unknown.</param>
public sealed record ManagedDevice(
    string Id,
    string Name,
    string OperatingSystem,
    string OsVersion,
    string Compliance,
    string ManagementAgent,
    DateTimeOffset? LastSync,
    DateTimeOffset? Enrolled,
    string EntraDeviceId,
    string User,
    string SerialNumber,
    string Owner)
{
    /// <summary>The fields read.</summary>
    public const string Select = "id,deviceName,operatingSystem,osVersion,complianceState,managementAgent,lastSyncDateTime,enrolledDateTime,azureADDeviceId,userPrincipalName,serialNumber,managedDeviceOwnerType";

    private const string Unlinked = "00000000-0000-0000-0000-000000000000";

    /// <summary>Whether Intune rates it compliant.</summary>
    public bool IsCompliant => string.Equals(Compliance, "compliant", StringComparison.OrdinalIgnoreCase);

    /// <summary>A managed device as Graph sends it.</summary>
    /// <param name="item">The device's JSON.</param>
    /// <returns>The device.</returns>
    public static ManagedDevice Read(JsonElement item) =>
        new(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "deviceName"),
            JsonFields.Text(item, "operatingSystem"),
            JsonFields.Text(item, "osVersion"),
            JsonFields.Text(item, "complianceState"),
            JsonFields.Text(item, "managementAgent"),
            JsonFields.When(item, "lastSyncDateTime"),
            JsonFields.When(item, "enrolledDateTime"),
            // Intune gives a device linked to nothing the all-zero id.
            JsonFields.Text(item, "azureADDeviceId") is { } linked && linked != Unlinked ? linked : string.Empty,
            JsonFields.Text(item, "userPrincipalName"),
            JsonFields.Text(item, "serialNumber"),
            JsonFields.Text(item, "managedDeviceOwnerType"));
}
