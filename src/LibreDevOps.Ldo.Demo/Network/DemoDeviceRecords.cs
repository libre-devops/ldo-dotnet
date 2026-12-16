using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's devices in Entra ID, the groups they are in, and the devices Intune
/// manages, laid out so that each kind of note shows somewhere: stale registrations, a device not
/// compliant, an Entra object disabled, and a laptop in Entra and Intune but not in Defender.
/// </summary>
public sealed class DemoDeviceRecords
{
    private const string Host = "graph.microsoft.com";
    private const string Devices = "/v1.0/devices";
    private const string Managed = "/v1.0/deviceManagement/managedDevices";
    private const string Groups = "/v1.0/groups";
    private readonly List<JsonObject> entra;
    private readonly List<JsonObject> intune;
    private readonly List<JsonObject> groups;

    // Each group's devices, by the last two digits of their object ids.
    private readonly Dictionary<string, string[]> members;

    internal DemoDeviceRecords(TimeProvider clock)
    {
        DateTimeOffset now = clock.GetUtcNow();
        entra =
        [
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a01", "lt-con-0142", "3f1d2c4b-6a7e-4b8f-9c0d-1e2f3a4b5c6d", "Windows", "10.0.26100.2605", true, "AzureAd", now.AddHours(-2)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a02", "lt-con-0087", "8c2b4a6d-1e3f-4a5b-8c7d-9e0f1a2b3c4d", "Windows", "10.0.22631.4602", true, "AzureAd", now.AddHours(-5)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a03", "lt-con-0087", "2d3e4f5a-6b7c-4d8e-9f0a-1b2c3d4e5f60", "Windows", "10.0.19045.3803", false, "AzureAd", now.AddDays(-610)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a04", "ws-con-0019", "5a6b7c8d-9e0f-4a1b-8c2d-3e4f5a6b7c8d", "Windows", "10.0.26100.2605", true, "ServerAd", now.AddDays(-1)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a05", "lt-con-0090", "1b2c3d4e-5f6a-4b7c-8d9e-0f1a2b3c4d5e", "Windows", "10.0.22631.4602", true, "AzureAd", now.AddDays(-12)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a06", "lt-con-0077", "7e8f9a0b-1c2d-4e3f-8a4b-5c6d7e8f9a0b", "Windows", "10.0.19045.3803", false, "AzureAd", now.AddDays(-46)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a07", "mac-con-0005", "9a0b1c2d-3e4f-4a5b-8c6d-7e8f9a0b1c2d", "MacMDM", "15.2", true, "Workplace", now.AddDays(-1)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a08", "kiosk-07", "4c5d6e7f-8a9b-4c0d-9e1f-2a3b4c5d6e7f", "Windows", "10.0.26100.2605", true, "AzureAd", now.AddDays(-3)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a09", "srv-sql-01", "6e7f8a9b-0c1d-4e2f-8a3b-4c5d6e7f8a9b", "Windows Server", "10.0.20348.2966", true, "ServerAd", now.AddHours(-1)),
            Entra("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a10", "lt-con-0200", "0f1e2d3c-4b5a-4968-8776-655443322110", "Windows", "10.0.26100.2605", true, "AzureAd", now.AddHours(-3)),
        ];
        intune =
        [
            Intune("5e1d0c3e-2222-4a5b-8c6d-000000000001", "lt-con-0142", "Windows", "10.0.26100.2605", "compliant", "3f1d2c4b-6a7e-4b8f-9c0d-1e2f3a4b5c6d", "morgan.lee@contoso.example", "PF4K2X01", now.AddHours(-2), now.AddDays(-400)),
            Intune("5e1d0c3e-2222-4a5b-8c6d-000000000002", "lt-con-0087", "Windows", "10.0.22631.4602", "noncompliant", "8c2b4a6d-1e3f-4a5b-8c7d-9e0f1a2b3c4d", "jordan.blake@contoso.example", "PF4K2X02", now.AddHours(-5), now.AddDays(-600)),
            Intune("5e1d0c3e-2222-4a5b-8c6d-000000000003", "lt-con-0090", "Windows", "10.0.22631.4602", "inGracePeriod", "1b2c3d4e-5f6a-4b7c-8d9e-0f1a2b3c4d5e", "sam.okafor@contoso.example", "PF4K2X03", now.AddDays(-12), now.AddDays(-500)),
            Intune("5e1d0c3e-2222-4a5b-8c6d-000000000004", "lt-con-0077", "Windows", "10.0.19045.3803", "noncompliant", "7e8f9a0b-1c2d-4e3f-8a4b-5c6d7e8f9a0b", "", "PF4K2X04", now.AddDays(-46), now.AddDays(-760)),
            Intune("5e1d0c3e-2222-4a5b-8c6d-000000000005", "mac-con-0005", "macOS", "15.2", "compliant", "9a0b1c2d-3e4f-4a5b-8c6d-7e8f9a0b1c2d", "riley.chen@contoso.example", "C02XK0AAJG5H", now.AddDays(-1), now.AddDays(-200)),
            Intune("5e1d0c3e-2222-4a5b-8c6d-000000000006", "kiosk-07", "Windows", "10.0.26100.2605", "compliant", "4c5d6e7f-8a9b-4c0d-9e1f-2a3b4c5d6e7f", "", "PF4K2X07", now.AddDays(-3), now.AddDays(-120)),
            Intune("5e1d0c3e-2222-4a5b-8c6d-000000000007", "lt-con-0200", "Windows", "10.0.26100.2605", "compliant", "0f1e2d3c-4b5a-4968-8776-655443322110", "priya.natarajan@contoso.example", "PF4K2X20", now.AddHours(-3), now.AddDays(-2)),
        ];
        groups =
        [
            Group("7b1d0c3e-1111-4a5b-8c6d-000000000001", "All Windows devices", dynamic: true),
            Group("7b1d0c3e-1111-4a5b-8c6d-000000000002", "Finance laptops", dynamic: false),
            Group("7b1d0c3e-1111-4a5b-8c6d-000000000003", "Defender pilot ring", dynamic: false),
            Group("7b1d0c3e-1111-4a5b-8c6d-000000000004", "Tier 0 servers", dynamic: false),
        ];
        members = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["7b1d0c3e-1111-4a5b-8c6d-000000000001"] = ["01", "02", "04", "05", "06", "08", "10"],
            ["7b1d0c3e-1111-4a5b-8c6d-000000000002"] = ["01"],
            ["7b1d0c3e-1111-4a5b-8c6d-000000000003"] = ["01", "10"],
            ["7b1d0c3e-1111-4a5b-8c6d-000000000004"] = ["09"],
        };
    }

    /// <summary>Whether reading Intune is refused with 403, as for the Azure CLI's sign-in, which never carries its permission.</summary>
    public bool RefusesIntune { get; set; }

    internal DemoAnswer? Answer(HttpMethod method, Uri url)
    {
        string path = Uri.UnescapeDataString(url.AbsolutePath);
        if (url.Host != Host || method != HttpMethod.Get)
        {
            return null;
        }

        string filter = FixtureReplies.QueryOf(url).GetValueOrDefault("$filter") ?? string.Empty;
        if (path == Managed)
        {
            return RefusesIntune
                ? new DemoAnswer(403, Error("Forbidden", "Application is not authorized to perform this operation."))
                : Listed(intune, Named(filter, "deviceName"));
        }

        if (path == Devices)
        {
            return Listed(entra, Named(filter, "displayName") ?? Starting(filter));
        }

        if (path == Groups)
        {
            return Listed(groups, Named(filter, "displayName"));
        }

        return path.Split('/', StringSplitOptions.RemoveEmptyEntries) switch
        {
            ["v1.0", "devices", string id, "transitiveMemberOf"] => MemberOf(id),
            ["v1.0", "groups", string id] => OneGroup(id),
            ["v1.0", "groups", string id, "transitiveMembers"] => GroupMembers(id),
            _ => null,
        };
    }

    // The groups a device is in, with an administrative unit as Graph's list holds one too.
    private DemoAnswer MemberOf(string id)
    {
        if (!entra.Any(device => FixtureReplies.Text(device, "id") == id))
        {
            return Missing(id);
        }

        JsonArray found = [.. groups.Where(group => members[FixtureReplies.Text(group, "id")].Any(member => id.EndsWith(member, StringComparison.Ordinal))).Select(group => group.DeepClone())];
        if (id.EndsWith("01", StringComparison.Ordinal))
        {
            found.Add(new JsonObject { ["@odata.type"] = "#microsoft.graph.administrativeUnit", ["id"] = "7b1d0c3e-1111-4a5b-8c6d-000000000099", ["displayName"] = "UK devices" });
        }

        return new DemoAnswer(200, new JsonObject { ["value"] = found }.ToJsonString());
    }

    // Only its own groups: the tenant's fixture answers for the groups PIM reads.
    private DemoAnswer? OneGroup(string id) =>
        groups.FirstOrDefault(group => string.Equals(FixtureReplies.Text(group, "id"), id, StringComparison.OrdinalIgnoreCase)) is { } group
            ? new DemoAnswer(200, group.ToJsonString())
            : null;

    // A group's devices, with a person in it too, as a group can hold both.
    private DemoAnswer? GroupMembers(string id)
    {
        if (!members.TryGetValue(id, out string[]? devices))
        {
            return null;
        }

        JsonArray found = [.. entra.Where(device => devices.Any(member => FixtureReplies.Text(device, "id").EndsWith(member, StringComparison.Ordinal))).Select(device => Typed(device, "#microsoft.graph.device"))];
        found.Add(new JsonObject { ["@odata.type"] = "#microsoft.graph.user", ["id"] = "c0ffee00-0000-4000-8000-000000000001", ["displayName"] = "Morgan Lee" });
        return new DemoAnswer(200, new JsonObject { ["value"] = found }.ToJsonString());
    }

    private static JsonObject Typed(JsonObject item, string type)
    {
        JsonObject copy = (JsonObject)item.DeepClone();
        copy["@odata.type"] = type;
        return copy;
    }

    private static DemoAnswer Missing(string id) => new(404, Error("Request_ResourceNotFound", $"Resource '{id}' does not exist."));

    private static DemoAnswer Listed(List<JsonObject> items, Func<JsonObject, bool>? keep) =>
        keep is null
            ? new DemoAnswer(400, Error("BadRequest", "Invalid filter clause."))
            : new DemoAnswer(200, new JsonObject { ["value"] = new JsonArray([.. items.Where(keep).Select(item => item.DeepClone())]) }.ToJsonString());

    private static Func<JsonObject, bool>? Named(string filter, string field)
    {
        string start = field + " eq ";
        return filter.StartsWith(start, StringComparison.Ordinal) && DemoDefender.Literal(filter[start.Length..]) is { } name
            ? item => string.Equals(FixtureReplies.Text(item, field), name, StringComparison.OrdinalIgnoreCase)
            : null;
    }

    private static Func<JsonObject, bool>? Starting(string filter)
    {
        const string Start = "startswith(displayName,";
        return filter.StartsWith(Start, StringComparison.Ordinal) && filter.EndsWith(')') && DemoDefender.Literal(filter[Start.Length..^1]) is { } prefix
            ? item => FixtureReplies.Text(item, "displayName").StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            : null;
    }

    private static JsonObject Entra(string id, string name, string deviceId, string os, string version, bool enabled, string trust, DateTimeOffset signedIn) => new()
    {
        ["id"] = id,
        ["displayName"] = name,
        ["deviceId"] = deviceId,
        ["operatingSystem"] = os,
        ["operatingSystemVersion"] = version,
        ["accountEnabled"] = enabled,
        ["trustType"] = trust,
        ["approximateLastSignInDateTime"] = Time(signedIn),
    };

    private static JsonObject Intune(string id, string name, string os, string version, string compliance, string entraDeviceId, string user, string serial, DateTimeOffset synced, DateTimeOffset enrolled) => new()
    {
        ["id"] = id,
        ["deviceName"] = name,
        ["operatingSystem"] = os,
        ["osVersion"] = version,
        ["complianceState"] = compliance,
        ["managementAgent"] = "mdm",
        ["lastSyncDateTime"] = Time(synced),
        ["enrolledDateTime"] = Time(enrolled),
        ["azureADDeviceId"] = entraDeviceId,
        ["userPrincipalName"] = user,
        ["serialNumber"] = serial,
        ["managedDeviceOwnerType"] = "company",
    };

    private static JsonObject Group(string id, string name, bool dynamic) => new()
    {
        ["@odata.type"] = "#microsoft.graph.group",
        ["id"] = id,
        ["displayName"] = name,
        ["groupTypes"] = dynamic ? new JsonArray("DynamicMembership") : [],
        ["securityEnabled"] = true,
    };

    private static string Time(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static string Error(string code, string message) =>
        new JsonObject { ["error"] = new JsonObject { ["code"] = code, ["message"] = message } }.ToJsonString();
}
