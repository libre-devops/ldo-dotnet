using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

/// <summary>One security control of the secure score: what it is worth, what it has, and how many resources pass and fail it.</summary>
/// <param name="Name">Its name, such as Enable MFA.</param>
/// <param name="Current">The points it has.</param>
/// <param name="Max">The points it is worth.</param>
/// <param name="Healthy">The resources that pass it.</param>
/// <param name="Unhealthy">The resources that fail it.</param>
/// <param name="NotApplicable">The resources it does not apply to.</param>
public sealed record SecureScoreControl(string Name, double? Current, double? Max, int Healthy, int Unhealthy, int NotApplicable)
{
    /// <summary>Gives the points it is costing the score.</summary>
    public double PointsLost => Math.Max(0, (Max ?? 0) - (Current ?? 0));

    /// <summary>Reads a control as Defender for Cloud gives it.</summary>
    /// <param name="item">It, as Defender for Cloud gives it.</param>
    /// <returns>The control.</returns>
    public static SecureScoreControl Read(JsonElement item)
    {
        JsonElement properties = JsonFields.Mapping(item, "properties");
        JsonElement score = JsonFields.Mapping(properties, "score");
        string name = JsonFields.Text(properties, "displayName");
        return new(
            name.Length > 0 ? name : JsonFields.Text(item, "name"),
            JsonFields.Number(score, "current"),
            JsonFields.Number(score, "max"),
            Count(properties, "healthyResourceCount"),
            Count(properties, "unhealthyResourceCount"),
            Count(properties, "notApplicableResourceCount"));
    }

    private static int Count(JsonElement properties, string name) =>
        JsonFields.Number(properties, name) is { } count and >= 0 and <= int.MaxValue ? (int)count : 0;
}
