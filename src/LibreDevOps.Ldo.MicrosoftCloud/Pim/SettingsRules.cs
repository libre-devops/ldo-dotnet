using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Turns a PIM policy's rules into settings. Resource Manager and Graph use the same rule ids.</summary>
internal static class SettingsRules
{
    // The fields an approver is named by, best first: Graph writes a description or a user or group
    // id, Resource Manager an id.
    private static readonly string[] ApproverNames = ["description", "userId", "groupId", "id"];

    public static PimSettings Read(RoleKey key, IEnumerable<JsonElement> rules)
    {
        Dictionary<string, JsonElement> byId = new(StringComparer.Ordinal);
        List<string> order = [];
        foreach (JsonElement rule in rules)
        {
            if (rule.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            string id = JsonFields.Text(rule, "id");
            if (!byId.ContainsKey(id))
            {
                order.Add(id);
            }

            // Where two rules share an id, the later one is read.
            byId[id] = rule.Clone();
        }

        JsonElement enablement = Rule(byId, "Enablement_EndUser_Assignment");
        JsonElement approval = JsonFields.Mapping(Rule(byId, "Approval_EndUser_Assignment"), "setting");
        JsonElement context = Rule(byId, "AuthenticationContext_EndUser_Assignment");
        return new PimSettings(
            key,
            JsonFields.Text(Rule(byId, "Expiration_EndUser_Assignment"), "maximumDuration"),
            Enabled(enablement, "multifactorauthentication"),
            Enabled(enablement, "justification"),
            Enabled(enablement, "ticketing"),
            IsTrue(approval, "isApprovalRequired"),
            Approvers(approval),
            IsTrue(context, "isEnabled") ? JsonFields.Text(context, "claimValue") : string.Empty,
            Expiry(byId, "Expiration_Admin_Eligibility"),
            Expiry(byId, "Expiration_Admin_Assignment"),
            [.. order.Select(id => byId[id])]);
    }

    private static JsonElement Rule(Dictionary<string, JsonElement> byId, string id) => byId.GetValueOrDefault(id);

    private static bool Enabled(JsonElement enablement, string what)
    {
        foreach (JsonElement rule in JsonFields.Items(enablement, "enabledRules"))
        {
            if (string.Equals(rule.ValueKind == JsonValueKind.String ? rule.GetString() : rule.GetRawText(), what, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    // Only the JSON value true: a string "true" or a number is not.
    private static bool IsTrue(JsonElement item, string name) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;

    private static List<string> Approvers(JsonElement approval)
    {
        List<string> approvers = [];
        foreach (JsonElement stage in JsonFields.Items(approval, "approvalStages"))
        {
            foreach (JsonElement approver in JsonFields.Items(stage, "primaryApprovers"))
            {
                string? named = ApproverNames
                    .Select(field => JsonFields.Text(approver, field))
                    .FirstOrDefault(text => text.Length > 0);
                if (named is not null)
                {
                    approvers.Add(named);
                }
            }
        }

        return approvers;
    }

    private static string Expiry(Dictionary<string, JsonElement> byId, string id)
    {
        if (!byId.TryGetValue(id, out JsonElement rule))
        {
            return string.Empty;
        }

        if (rule.TryGetProperty("isExpirationRequired", out JsonElement required) && required.ValueKind == JsonValueKind.False)
        {
            return "permanent allowed";
        }

        string longest = JsonFields.Text(rule, "maximumDuration");
        return longest.Length > 0 ? longest : "required";
    }
}
