using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

/// <summary>A Defender for Cloud plan on a subscription, such as VirtualMachines or KeyVaults, and whether it is on.</summary>
/// <param name="Name">The plan.</param>
/// <param name="Tier">Standard when it is on, Free when it is off.</param>
/// <param name="SubPlan">Which of the plan's levels, such as P2, when it has them.</param>
/// <param name="EnabledSince">When it was turned on.</param>
/// <param name="Deprecated">Whether Microsoft has retired it.</param>
public sealed record DefenderPlan(string Name, string Tier, string SubPlan, DateTimeOffset? EnabledSince, bool Deprecated)
{
    /// <summary>Gives whether it is on.</summary>
    public bool On => string.Equals(Tier, "Standard", StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads a plan as Defender for Cloud gives it.</summary>
    /// <param name="item">It, as Defender for Cloud gives it.</param>
    /// <returns>The plan.</returns>
    public static DefenderPlan Read(JsonElement item)
    {
        JsonElement properties = JsonFields.Mapping(item, "properties");
        return new(
            JsonFields.Text(item, "name"),
            JsonFields.Text(properties, "pricingTier"),
            JsonFields.Text(properties, "subPlan"),
            JsonFields.When(properties, "enablementTime"),
            JsonFields.Flag(properties, "deprecated") is true);
    }
}
