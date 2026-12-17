using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's app credentials and Key Vaults, dated from now so something is always ending soon: two
/// vaults that answer, and kv-contoso-finance, which refuses, as a vault the person has no role on does.
/// </summary>
internal static class DemoExpiry
{
    /// <summary>The vaults the demo profile names, the refusing one last.</summary>
    public static readonly IReadOnlyList<string> Vaults = ["kv-contoso-app", "kv-contoso-soc", "kv-contoso-finance"];

    private const string Graph = "graph.microsoft.com";
    private const string VaultDomain = ".vault.azure.net";
    private const string Expenses = "a1a1a1a1-0000-0000-0000-000000000001";

    /// <summary>Answers a read of apps' credentials or of a vault's items; null for anything else.</summary>
    /// <param name="method">The request's method.</param>
    /// <param name="url">Its address.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The answer, or null.</returns>
    public static DemoAnswer? Answer(HttpMethod method, Uri url, DateTimeOffset now)
    {
        if (method != HttpMethod.Get)
        {
            return null;
        }

        if (url.Host.EndsWith(VaultDomain, StringComparison.OrdinalIgnoreCase))
        {
            return Vault(url.Host[..^VaultDomain.Length], url.AbsolutePath, now);
        }

        if (!string.Equals(url.Host, Graph, StringComparison.OrdinalIgnoreCase)
            || !FixtureReplies.QueryOf(url).GetValueOrDefault("$select", string.Empty).Contains("passwordCredentials", StringComparison.Ordinal))
        {
            return null;
        }

        return url.AbsolutePath switch
        {
            "/v1.0/applications" => Ok(List(Applications(now))),
            "/v1.0/servicePrincipals" => Ok(List(ServicePrincipals(now))),
            _ => null,
        };
    }

    private static List<JsonObject> Applications(DateTimeOffset now) =>
    [
        App("c0000000-0000-0000-0000-000000000001", Expenses, "Contoso Expenses",
            [Secret(1, "Production", "Kx9", now.AddDays(-356), now.AddDays(9))],
            [Certificate(2, "CN=expenses.contoso.com", now.AddDays(-65), now.AddDays(300))]),
        App("c0000000-0000-0000-0000-000000000002", "a1a1a1a1-0000-0000-0000-000000000002", "SOC automation",
            [Secret(3, "Runbooks", "p7Q", now.AddDays(-339), now.AddDays(26)), Secret(4, "Before the move", "zT2", now.AddDays(-380), now.AddDays(-15))],
            []),
        App("c0000000-0000-0000-0000-000000000003", "a1a1a1a1-0000-0000-0000-000000000003", "HR sync",
            [],
            [Certificate(5, "CN=hr-sync.contoso.com", now.AddDays(-305), now.AddDays(60))]),
        App("c0000000-0000-0000-0000-000000000004", "a1a1a1a1-0000-0000-0000-000000000004", "Build pipeline",
            [Secret(8, string.Empty, "Bv4", now.AddDays(-330), now.AddDays(400))],
            []),
        App("c0000000-0000-0000-0000-000000000005", "a1a1a1a1-0000-0000-0000-000000000005", "Graph Explorer trial", [], []),
    ];

    private static List<JsonObject> ServicePrincipals(DateTimeOffset now) =>
    [
        App("d0000000-0000-0000-0000-000000000001", Expenses, "Contoso Expenses", [], []),
        App("d0000000-0000-0000-0000-000000000002", "a1a1a1a1-0000-0000-0000-000000000010", "Contoso HR (SAML)",
            [],
            [Certificate(6, "CN=Microsoft Azure Federated SSO Certificate", now.AddDays(-347), now.AddDays(18))]),
        App("d0000000-0000-0000-0000-000000000003", "a1a1a1a1-0000-0000-0000-000000000011", "Contoso Wiki (SAML)",
            [],
            [Certificate(7, "CN=Microsoft Azure Federated SSO Certificate", now.AddDays(-225), now.AddDays(140))]),
    ];

    private static DemoAnswer? Vault(string vault, string path, DateTimeOffset now)
    {
        if (vault == "kv-contoso-finance")
        {
            return new DemoAnswer(403, new JsonObject
            {
                ["error"] = new JsonObject
                {
                    ["code"] = "Forbidden",
                    ["message"] = "Caller is not authorized to perform action on resource.",
                    ["innererror"] = new JsonObject { ["code"] = "ForbiddenByRbac" },
                },
            }.ToJsonString());
        }

        List<JsonObject>? items = (vault, path) switch
        {
            ("kv-contoso-app", "/secrets") =>
            [
                Item(vault, "secrets", "sql-admin-password", now.AddDays(12), contentType: "text/plain"),
                Item(vault, "secrets", "storage-connection", now.AddDays(75)),
                Item(vault, "secrets", "legacy-api-key", now.AddDays(-3)),
                Item(vault, "secrets", "old-ftp-password", now.AddDays(-40), enabled: false),
                Item(vault, "secrets", "app-contoso-com", now.AddDays(21), contentType: "application/x-pkcs12", managed: true),
            ],
            ("kv-contoso-app", "/certificates") => [Item(vault, "certificates", "app-contoso-com", now.AddDays(21))],
            ("kv-contoso-app", "/keys") =>
            [
                Item(vault, "keys", "data-encryption", now.AddDays(200)),
                Item(vault, "keys", "signing-2025", null),
                Item(vault, "keys", "app-contoso-com", now.AddDays(21), managed: true),
            ],
            ("kv-contoso-soc", "/secrets") =>
            [
                Item(vault, "secrets", "defender-api-client-secret", now.AddDays(5)),
                Item(vault, "secrets", "jira-api-token", now.AddDays(150)),
            ],
            ("kv-contoso-soc", "/certificates") => [Item(vault, "certificates", "soc-automation", now.AddDays(28))],
            ("kv-contoso-soc", "/keys") => [],
            _ => null,
        };
        return items is null ? null : Ok(new JsonObject { ["value"] = new JsonArray([.. items]), ["nextLink"] = null });
    }

    private static JsonObject App(string id, string appId, string name, JsonObject[] secrets, JsonObject[] certificates) => new()
    {
        ["id"] = id,
        ["appId"] = appId,
        ["displayName"] = name,
        ["passwordCredentials"] = new JsonArray([.. secrets]),
        ["keyCredentials"] = new JsonArray([.. certificates]),
    };

    private static JsonObject Secret(int number, string name, string hint, DateTimeOffset starts, DateTimeOffset ends) => new()
    {
        ["displayName"] = name.Length > 0 ? name : null,
        ["hint"] = hint,
        ["keyId"] = KeyId(number),
        ["startDateTime"] = Written(starts),
        ["endDateTime"] = Written(ends),
    };

    private static JsonObject Certificate(int number, string name, DateTimeOffset starts, DateTimeOffset ends) => new()
    {
        ["displayName"] = name,
        ["type"] = "AsymmetricX509Cert",
        ["usage"] = "Verify",
        ["keyId"] = KeyId(number),
        ["startDateTime"] = Written(starts),
        ["endDateTime"] = Written(ends),
    };

    // An item as a vault lists it: its dates as seconds since 1970, and a key's identifier as its kid.
    private static JsonObject Item(string vault, string kind, string name, DateTimeOffset? expires, string? contentType = null, bool enabled = true, bool managed = false)
    {
        JsonObject attributes = new()
        {
            ["enabled"] = enabled,
            ["created"] = 1_700_000_000,
            ["updated"] = 1_700_000_000,
            ["recoveryLevel"] = "Recoverable+Purgeable",
        };
        if (expires is { } when)
        {
            attributes["exp"] = when.ToUnixTimeSeconds();
        }

        JsonObject item = new() { [kind == "keys" ? "kid" : "id"] = $"https://{vault}{VaultDomain}/{kind}/{name}", ["attributes"] = attributes };
        if (contentType is not null)
        {
            item["contentType"] = contentType;
        }

        if (managed)
        {
            item["managed"] = true;
        }

        return item;
    }

    // A made-up key id, a placeholder GUID.
    private static string KeyId(int number) => string.Create(CultureInfo.InvariantCulture, $"e0000000-0000-0000-0000-{number:000000000000}");

    private static string Written(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static JsonObject List(IEnumerable<JsonObject> items) => new() { ["value"] = new JsonArray([.. items]) };

    private static DemoAnswer Ok(JsonObject body) => new(200, body.ToJsonString());
}
