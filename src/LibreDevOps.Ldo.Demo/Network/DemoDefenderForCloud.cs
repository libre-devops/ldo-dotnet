using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's two subscriptions as Defender for Cloud sees them: production with two High
/// recommendations failing and most plans on, development with a Medium and a Low failing and only
/// the free plans.
/// </summary>
internal static class DemoDefenderForCloud
{
    /// <summary>The production subscription.</summary>
    public const string Production = "cccccccc-0000-0000-0000-000000000001";

    /// <summary>The development subscription, the one the demo's PIM requests name.</summary>
    public const string Development = "cccccccc-0000-0000-0000-000000000002";

    private const string ResourceManager = "management.azure.com";
    private const string Security = "/providers/Microsoft.Security/";

    /// <summary>Answers a read of the subscriptions or of Defender for Cloud; null for anything else.</summary>
    /// <param name="method">The request's method.</param>
    /// <param name="url">Its address.</param>
    /// <returns>The answer, or null.</returns>
    public static DemoAnswer? Answer(HttpMethod method, Uri url)
    {
        if (method != HttpMethod.Get || !string.Equals(url.Host, ResourceManager, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (url.AbsolutePath == "/subscriptions")
        {
            return Ok(Listed(Subscription(Production, "sub-contoso-platform-prod"), Subscription(Development, "sub-contoso-platform-dev")));
        }

        string[] parts = url.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts is not ["subscriptions", var id, "providers", "Microsoft.Security", .. var rest] || id is not (Production or Development))
        {
            return null;
        }

        bool production = id == Production;
        return rest switch
        {
            ["secureScores", "ascScore"] => Ok(production ? Score(31.5, 58) : Score(22, 40)),
            ["secureScoreControls"] => Ok(production ? Listed(Control("Enable MFA", 0, 10, 0, 1), Control("Remediate vulnerabilities", 3, 6, 4, 2), Control("Encrypt data in transit", 4, 4, 9, 0)) : Listed(Control("Restrict unauthorized network access", 2, 4, 3, 2))),
            ["assessments"] => Ok(production
                ? Listed(
                    Assessment(1, id, string.Empty, "MFA should be enabled on accounts with owner permissions on subscriptions", "High", "Unhealthy"),
                    Assessment(2, id, "/resourceGroups/rg-web/providers/Microsoft.Compute/virtualMachines/vm-web-01", "Machines should have vulnerability findings resolved", "High", "Unhealthy"),
                    Assessment(3, id, "/resourceGroups/rg-web/providers/Microsoft.Storage/storageAccounts/stcontosoweb", "Storage accounts should restrict network access", "Medium", "Unhealthy"),
                    Assessment(4, id, "/resourceGroups/rg-web/providers/Microsoft.Web/sites/app-contoso", "App Service apps should only be accessible over HTTPS", "High", "Healthy"))
                : Listed(
                    Assessment(5, id, "/resourceGroups/rg-dev/providers/Microsoft.Network/networkSecurityGroups/nsg-dev", "Management ports should be closed on your virtual machines", "Medium", "Unhealthy"),
                    Assessment(6, id, "/resourceGroups/rg-dev/providers/Microsoft.KeyVault/vaults/kv-contoso-dev", "Resource logs in Key Vault should be enabled", "Low", "Unhealthy"))),
            ["pricings"] => Ok(production
                ? Listed(Plan("VirtualMachines", "Standard", "P2"), Plan("KeyVaults", "Standard", null), Plan("StorageAccounts", "Standard", "DefenderForStorageV2"), Plan("CloudPosture", "Free", null))
                : Listed(Plan("VirtualMachines", "Free", null), Plan("KeyVaults", "Free", null), Plan("StorageAccounts", "Free", null), Plan("CloudPosture", "Free", null))),
            _ => null,
        };
    }

    private static DemoAnswer Ok(JsonObject body) => new(200, body.ToJsonString());

    private static JsonObject Listed(params JsonObject[] items) => new() { ["value"] = new JsonArray([.. items]) };

    private static JsonObject Subscription(string id, string name) => new()
    {
        ["id"] = $"/subscriptions/{id}",
        ["subscriptionId"] = id,
        ["tenantId"] = DemoTenant.TenantId,
        ["displayName"] = name,
        ["state"] = "Enabled",
    };

    private static JsonObject Score(double current, double max) => new()
    {
        ["id"] = "ascScore",
        ["properties"] = new JsonObject { ["score"] = new JsonObject { ["current"] = current, ["max"] = max, ["percentage"] = Math.Round(current / max, 4) } },
    };

    private static JsonObject Control(string name, double current, double max, int healthy, int unhealthy) => new()
    {
        ["name"] = name.Replace(' ', '-'),
        ["properties"] = new JsonObject
        {
            ["displayName"] = name,
            ["score"] = new JsonObject { ["current"] = current, ["max"] = max },
            ["healthyResourceCount"] = healthy,
            ["unhealthyResourceCount"] = unhealthy,
            ["notApplicableResourceCount"] = 0,
        },
    };

    private static JsonObject Assessment(int number, string subscription, string resource, string name, string severity, string status) => new()
    {
        ["id"] = $"/subscriptions/{subscription}{resource}{Security}assessments/dddddddd-0000-0000-0000-{number:000000000000}",
        ["name"] = name,
        ["properties"] = new JsonObject
        {
            ["displayName"] = name,
            ["status"] = new JsonObject { ["code"] = status },
            ["metadata"] = new JsonObject { ["severity"] = severity },
        },
    };

    private static JsonObject Plan(string name, string tier, string? subPlan) => new()
    {
        ["name"] = name,
        ["properties"] = new JsonObject { ["pricingTier"] = tier, ["subPlan"] = subPlan },
    };
}
