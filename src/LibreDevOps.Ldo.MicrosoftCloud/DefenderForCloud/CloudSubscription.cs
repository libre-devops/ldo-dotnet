using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

/// <summary>An Azure subscription the sign-in can see.</summary>
/// <param name="Id">Its id, a GUID.</param>
/// <param name="Name">Its display name.</param>
/// <param name="State">Enabled, Warned, PastDue, Disabled or Deleted.</param>
/// <param name="TenantId">The tenant it belongs to.</param>
public sealed record CloudSubscription(string Id, string Name, string State, string TenantId)
{
    /// <summary>Reads a subscription as Resource Manager gives it.</summary>
    /// <param name="item">It, as Resource Manager gives it.</param>
    /// <returns>The subscription.</returns>
    public static CloudSubscription Read(JsonElement item) => new(
        JsonFields.Text(item, "subscriptionId"),
        JsonFields.Text(item, "displayName"),
        JsonFields.Text(item, "state"),
        JsonFields.Text(item, "tenantId"));
}
