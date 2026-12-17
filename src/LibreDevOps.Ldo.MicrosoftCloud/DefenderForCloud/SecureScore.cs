using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

/// <summary>A subscription's Defender for Cloud secure score.</summary>
/// <param name="Current">The points it has.</param>
/// <param name="Max">The points there are.</param>
/// <param name="Percentage">Its share of them, from 0 to 1.</param>
public sealed record SecureScore(double? Current, double? Max, double? Percentage)
{
    /// <summary>Reads the score as Defender for Cloud gives it.</summary>
    /// <param name="item">It, as Defender for Cloud gives it.</param>
    /// <returns>The score.</returns>
    public static SecureScore Read(JsonElement item)
    {
        JsonElement score = JsonFields.Mapping(JsonFields.Mapping(item, "properties"), "score");
        return new(JsonFields.Number(score, "current"), JsonFields.Number(score, "max"), JsonFields.Number(score, "percentage"));
    }
}
