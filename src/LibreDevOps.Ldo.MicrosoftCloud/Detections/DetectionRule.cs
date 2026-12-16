using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.MicrosoftCloud.Detections;

/// <summary>
/// One Defender XDR custom detection rule, as Graph's <c>security/rules/detectionRules</c> returns
/// it, read as ldo-cli reads it: the current shape (<c>status</c>, <c>schedule</c>,
/// <c>queryCondition</c>, <c>detectionAction</c>), with the legacy <c>isEnabled</c>, schedule
/// <c>period</c>, <c>category</c> and <c>mitreTechniques</c> read when a rule has only those.
/// Since the API stopped reporting how each run went, a status of autoDisabled, Defender turning
/// the rule off itself (usually after its query failed again and again), is the sign left.
/// </summary>
/// <param name="Id">Its id.</param>
/// <param name="DisplayName">Its name.</param>
/// <param name="Description">What it is for.</param>
/// <param name="Status">enabled, disabled or autoDisabled.</param>
/// <param name="Frequency">How often it runs, as ISO 8601 (PT0S is continuous).</param>
/// <param name="NextRun">When it runs next.</param>
/// <param name="Title">The alert's title.</param>
/// <param name="Severity">The alert's severity.</param>
/// <param name="Tactics">Its ATT&amp;CK tactics, in the order it lists them.</param>
/// <param name="Techniques">Its techniques and sub-techniques, together.</param>
/// <param name="Query">Its query.</param>
/// <param name="CreatedBy">Who made it.</param>
/// <param name="Created">When.</param>
/// <param name="ModifiedBy">Who last changed it.</param>
/// <param name="Modified">When.</param>
/// <param name="Raw">The rule as Graph returned it, for the export.</param>
public sealed record DetectionRule(
    string Id,
    string DisplayName,
    string Description,
    string Status,
    string Frequency,
    DateTimeOffset? NextRun,
    string Title,
    string Severity,
    IReadOnlyList<string> Tactics,
    IReadOnlyList<string> Techniques,
    string Query,
    string CreatedBy,
    DateTimeOffset? Created,
    string ModifiedBy,
    DateTimeOffset? Modified,
    JsonObject Raw)
{
    // How often a rule runs, as a person says it. PT0S is continuous: the rule runs on events
    // as they arrive.
    private static readonly Dictionary<string, string> Frequencies = new(StringComparer.Ordinal)
    {
        ["PT0S"] = "continuous",
        ["PT1H"] = "every 1h",
        ["PT3H"] = "every 3h",
        ["PT12H"] = "every 12h",
        ["PT24H"] = "every 24h",
        ["P1D"] = "every 24h",
    };

    // The legacy schedule period, as the frequency it stood for.
    private static readonly Dictionary<string, string> LegacyPeriods = new(StringComparer.Ordinal)
    {
        ["0"] = "PT0S",
        ["1H"] = "PT1H",
        ["3H"] = "PT3H",
        ["12H"] = "PT12H",
        ["24H"] = "PT24H",
    };

    /// <summary>Whether Defender turned the rule off itself, usually after its query kept failing.</summary>
    public bool AutoDisabled => string.Equals(Status, "autoDisabled", StringComparison.OrdinalIgnoreCase);

    /// <summary>How often it runs, as a person says it: continuous, every 3h.</summary>
    public string Schedule => Frequencies.GetValueOrDefault(Frequency, Frequency.Length > 0 ? Frequency : "-");

    /// <summary>A rule as Graph returns it, in the current shape or the legacy one.</summary>
    /// <param name="data">The rule.</param>
    /// <returns>It, read.</returns>
    public static DetectionRule Read(JsonObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        JsonObject schedule = RuleFields.Mapping(data, "schedule");
        JsonObject template = AlertTemplate(data);
        (List<string> tactics, List<string> techniques) = Mitre(template);
        return new DetectionRule(
            RuleFields.Text(data, "id"),
            RuleFields.Text(data, "displayName"),
            RuleFields.Text(data, "description"),
            RuleStatus(data),
            RuleFrequency(data),
            When(schedule, "nextRunDateTime"),
            RuleFields.Text(template, "title"),
            RuleFields.Text(template, "severity"),
            tactics,
            techniques,
            RuleFields.Text(RuleFields.Mapping(data, "queryCondition"), "queryText"),
            RuleFields.Text(data, "createdBy"),
            When(data, "createdDateTime"),
            RuleFields.Text(data, "lastModifiedBy"),
            When(data, "lastModifiedDateTime"),
            data);
    }

    /// <summary>The alert a rule raises: detectionAction.alertTemplate.</summary>
    /// <param name="data">The rule.</param>
    /// <returns>The template, or an empty object.</returns>
    public static JsonObject AlertTemplate(JsonObject data) => RuleFields.Mapping(RuleFields.Mapping(data, "detectionAction"), "alertTemplate");

    /// <summary>status, else what the legacy isEnabled said, else empty.</summary>
    /// <param name="data">The rule.</param>
    /// <returns>The status.</returns>
    public static string RuleStatus(JsonObject data)
    {
        string status = RuleFields.Text(data, "status");
        return status.Length > 0 ? status : RuleFields.Flag(data, "isEnabled") switch
        {
            null => string.Empty,
            true => "enabled",
            false => "disabled",
        };
    }

    /// <summary>schedule.frequency, else the legacy period as one, else empty.</summary>
    /// <param name="data">The rule.</param>
    /// <returns>The frequency.</returns>
    public static string RuleFrequency(JsonObject data)
    {
        JsonObject schedule = RuleFields.Mapping(data, "schedule");
        string frequency = RuleFields.Text(schedule, "frequency");
        return frequency.Length > 0 ? frequency : LegacyPeriods.GetValueOrDefault(RuleFields.Text(schedule, "period"), string.Empty);
    }

    // The tactics, and every technique and sub-technique under them; the legacy category and
    // mitreTechniques when a rule has no tactics.
    private static (List<string> Tactics, List<string> Techniques) Mitre(JsonObject template)
    {
        List<string> tactics = [];
        List<string> techniques = [];
        foreach (JsonObject tactic in RuleFields.Items(template, "tactics").Select(RuleFields.Mapping))
        {
            tactics.Add(RuleFields.Text(tactic, "tactic"));
            foreach (JsonObject technique in RuleFields.Items(tactic, "techniques").Select(RuleFields.Mapping))
            {
                techniques.Add(RuleFields.Text(technique, "technique"));
                techniques.AddRange(RuleFields.Items(technique, "subTechniques").Select(RuleFields.Text));
            }
        }

        if (tactics.Count == 0 && RuleFields.Text(template, "category").Length > 0)
        {
            tactics.Add(RuleFields.Text(template, "category"));
            techniques.AddRange(RuleFields.Items(template, "mitreTechniques").Select(RuleFields.Text));
        }

        return ([.. tactics.Where(item => item.Length > 0)], [.. techniques.Where(item => item.Length > 0)]);
    }

    private static DateTimeOffset? When(JsonObject data, string key) =>
        DateTimeOffset.TryParse(RuleFields.Text(data, key), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset when) ? when : null;
}
