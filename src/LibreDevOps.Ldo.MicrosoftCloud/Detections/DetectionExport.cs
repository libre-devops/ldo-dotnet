using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Yaml;

namespace LibreDevOps.Ldo.MicrosoftCloud.Detections;

/// <summary>One rule as a file: where it goes under the export folder, what it holds, and what the person should review before committing it.</summary>
/// <param name="Rule">The rule.</param>
/// <param name="Path">Where it goes: its first tactic's folder and its name, such as command-and-control/certutil.yaml.</param>
/// <param name="Text">The file.</param>
/// <param name="Notes">What to review, each also a TODO(export) comment in the file.</param>
public sealed record ExportedRule(DetectionRule Rule, string Path, string Text, IReadOnlyList<string> Notes);

/// <summary>
/// Custom detection rules as YAML files for terraform-msgraph-xdr-custom-detection-rules, as
/// <c>ldo xdr detections export</c> writes them, byte for byte: Graph's camelCase becomes the
/// module's snake_case authoring schema; each file goes under its first ATT&amp;CK tactic in kebab
/// case, else uncategorised; the rule's id is kept unless asked not to, so that terraform import
/// lines up; a look-back, or a way of grouping events, alerts or incidents, is written only where
/// it is not what Defender gives a rule that names none, which is what the module sends too; and
/// what cannot be converted, or that the module's schema would refuse, becomes a
/// TODO(export) comment, never dropped quietly. What a rule holds reaches the file only as YAML
/// values, quoted where they need to be, or in a comment flattened to one line, so a rule's name
/// or text cannot add keys.
/// </summary>
public static partial class DetectionExport
{
    /// <summary>Where the module's authoring schema is, for the file's first line.</summary>
    public const string SchemaUrl = "https://raw.githubusercontent.com/libre-devops/terraform-msgraph-xdr-custom-detection-rules/main/schema/custom-detection.schema.json";

    // The 14 enterprise ATT&CK tactics, as the module (and Graph) spell them.
    private static readonly HashSet<string> Tactics = new(StringComparer.Ordinal)
    {
        "Reconnaissance", "ResourceDevelopment", "InitialAccess", "Execution", "Persistence", "PrivilegeEscalation", "DefenseEvasion",
        "CredentialAccess", "Discovery", "LateralMovement", "Collection", "CommandAndControl", "Exfiltration", "Impact",
    };

    // The alert's texts kept as they are, when there.
    private static readonly string[] AlertTexts = ["title", "description"];

    // The one family of Graph names whose snake case is not the camelCase split.
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["oAuthApplications"] = "oauth_applications",
        ["oAuthAppIdColumn"] = "oauth_app_id_column",
    };

    // The look-back Graph gives a rule that names none, by its frequency.
    private static readonly Dictionary<string, string> Lookbacks = new(StringComparer.Ordinal)
    {
        ["PT1H"] = "PT4H",
        ["PT3H"] = "PT12H",
        ["PT12H"] = "P2D",
        ["PT24H"] = "P30D",
        ["P1D"] = "P30D",
    };

    // What alerts can be grouped by, in Graph's name and the module's, that of its entity mappings.
    private static readonly Dictionary<string, string> Grouping = new(StringComparer.Ordinal)
    {
        ["url"] = "urls",
        ["user"] = "accounts",
        ["file"] = "files",
        ["machine"] = "hosts",
        ["ip"] = "ips",
        ["process"] = "processes",
        ["mailbox"] = "mailboxes",
        ["mailCluster"] = "mail_clusters",
        ["mailMessage"] = "mail_messages",
        ["securityGroup"] = "security_groups",
        ["registryValue"] = "registry_values",
        ["cloudApplication"] = "cloud_applications",
        ["oAuthApplication"] = "oauth_applications",
        ["azureResource"] = "azure_resources",
        ["amazonResource"] = "amazon_resources",
        ["googleCloudResource"] = "google_cloud_resources",
        ["teamsMessage"] = "teams_messages",
        ["dns"] = "dns",
        ["aiAgent"] = "ai_agents",
    };

    /// <summary>Each rule as a file of its own. A rule whose name makes the same file as one before it gets its id added, so neither is lost.</summary>
    /// <param name="rules">The rules, as Graph returns them.</param>
    /// <param name="keepId">Whether to keep each rule's id.</param>
    /// <param name="now">The time of the export, for the header.</param>
    /// <param name="exporter">What exported it, for the header.</param>
    /// <returns>The files.</returns>
    public static IReadOnlyList<ExportedRule> ExportAll(IEnumerable<JsonObject> rules, bool keepId, DateTimeOffset now, string exporter)
    {
        ArgumentNullException.ThrowIfNull(rules);
        List<ExportedRule> exported = [];
        HashSet<string> taken = new(StringComparer.Ordinal);
        foreach (ExportedRule found in rules.Select(data => Export(data, keepId, now, exporter)))
        {
            string path = taken.Contains(found.Path) ? WithId(found) : found.Path;
            taken.Add(path);
            exported.Add(found with { Path = path });
        }

        return exported;
    }

    /// <summary>One rule, as Graph returns it, as the module's YAML, with a header saying where it came from and what to review.</summary>
    /// <param name="data">The rule.</param>
    /// <param name="keepId">Whether to keep its id.</param>
    /// <param name="now">The time of the export.</param>
    /// <param name="exporter">What exported it.</param>
    /// <returns>The file.</returns>
    public static ExportedRule Export(JsonObject data, bool keepId, DateTimeOffset now, string exporter)
    {
        ArgumentNullException.ThrowIfNull(data);
        List<string> notes = [];
        JsonObject spec = Spec(data, keepId, notes);
        List<string> header =
        [
            $"# yaml-language-server: $schema={SchemaUrl}",
            "#",
            $"# Exported from Microsoft Defender XDR by {exporter} on {now.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}Z.",
        ];
        if (keepId)
        {
            header.Add("# The id is the server assigned rule id, kept on purpose: the Terraform module keys");
            header.Add("# rules by id, so terraform import addresses and later plans line up. New rules");
            header.Add("# authored by hand should omit id. Review this file before committing.");
        }

        header.AddRange(notes.Select(note => $"# TODO(export): {OneLine(note)}"));
        string text = string.Join('\n', header) + "\n" + YamlText.Write(spec);
        DetectionRule rule = DetectionRule.Read(data);
        return new ExportedRule(rule, PathFor(rule, spec), text, notes);
    }

    // The rule in the module's authoring schema, noting what needs review.
    private static JsonObject Spec(JsonObject data, bool keepId, List<string> notes)
    {
        JsonObject spec = [];
        if (keepId && RuleFields.Text(data, "id").Length > 0)
        {
            spec["id"] = RuleFields.Text(data, "id");
        }

        spec["display_name"] = RuleFields.Text(data, "displayName");
        if (RuleFields.Text(data, "description").Length > 0)
        {
            spec["description"] = RuleFields.Text(data, "description");
        }

        spec["status"] = Status(data, notes);
        spec["frequency"] = Frequency(data, notes);
        string lookback = Lookback(data, (string)spec["frequency"]!);
        if (lookback.Length > 0)
        {
            spec["lookback"] = lookback;
        }

        spec["query"] = RuleFields.Text(RuleFields.Mapping(data, "queryCondition"), "queryText");
        spec["alert"] = Alert(DetectionRule.AlertTemplate(data), notes);
        JsonObject action = RuleFields.Mapping(data, "detectionAction");
        JsonArray groups = DeviceGroups(action);
        if (groups.Count > 0)
        {
            spec["device_groups"] = groups;
        }

        IReadOnlyList<JsonNode?> workspaces = RuleFields.Items(RuleFields.Mapping(action, "organizationalScope"), "logAnalyticsWorkspaceIds");
        if (workspaces.Count > 0)
        {
            spec["log_analytics_workspace_ids"] = new JsonArray([.. workspaces.Select(workspace => (JsonNode?)RuleFields.Text(workspace))]);
        }

        JsonObject incident = Incident(action, notes);
        if (incident.Count > 0)
        {
            spec["incident"] = incident;
        }

        JsonObject actions = AutomatedActions(action, notes);
        if (actions.Count > 0)
        {
            spec["automated_actions"] = actions;
        }

        return spec;
    }

    private static string Status(JsonObject data, List<string> notes)
    {
        string status = DetectionRule.RuleStatus(data);
        if (status.Length == 0)
        {
            return "enabled";
        }

        if (string.Equals(status, "autoDisabled", StringComparison.OrdinalIgnoreCase))
        {
            notes.Add("Defender turned this rule off itself (autoDisabled), usually after its query failed again and again; it is exported as disabled: fix the query before enabling it.");
            return "disabled";
        }

        return status;
    }

    private static string Frequency(JsonObject data, List<string> notes)
    {
        string frequency = DetectionRule.RuleFrequency(data);
        if (frequency.Length > 0)
        {
            return frequency;
        }

        string period = RuleFields.Text(RuleFields.Mapping(data, "schedule"), "period");
        notes.Add($"legacy schedule period {Repr(period)} has no mapping; defaulted to PT24H, review.");
        return "PT24H";
    }

    // The rule's own look-back, or empty where it is Defender's default for the frequency, or the
    // rule is Continuous, which has none.
    private static string Lookback(JsonObject data, string frequency)
    {
        string lookback = RuleFields.Text(RuleFields.Mapping(data, "schedule"), "lookback");
        bool usual = Lookbacks.TryGetValue(frequency, out string? given) && lookback == given;
        return lookback.Length == 0 || usual || frequency == "PT0S" ? string.Empty : lookback;
    }

    private static JsonObject Alert(JsonObject template, List<string> notes)
    {
        JsonObject alert = [];
        foreach (string key in AlertTexts.Where(key => RuleFields.Text(template, key).Length > 0))
        {
            alert[key] = RuleFields.Text(template, key);
        }

        alert["severity"] = RuleFields.Text(template, "severity");
        if (RuleFields.Text(template, "eventGroupingKind") == "singleAlert")
        {
            alert["event_grouping_kind"] = "singleAlert";
        }

        if (RuleFields.Text(template, "recommendedActions").Length > 0)
        {
            alert["recommended_actions"] = RuleFields.Text(template, "recommendedActions");
        }

        JsonArray mitre = Mitre(template, notes);
        if (mitre.Count > 0)
        {
            alert["mitre"] = mitre;
        }

        JsonObject details = Unannotated(RuleFields.Mapping(template, "customDetails"));
        if (details.Count > 0)
        {
            alert["custom_details"] = details;
        }

        JsonObject mappings = EntityMappings(template, notes);
        if (mappings.Count > 0)
        {
            alert["entity_mappings"] = mappings;
        }

        return alert;
    }

    // The tactics, each with its techniques (a sub-technique keeps its parent).
    private static JsonArray Mitre(JsonObject template, List<string> notes)
    {
        JsonArray entries = [];
        foreach (JsonObject tactic in RuleFields.Items(template, "tactics").Select(RuleFields.Mapping))
        {
            JsonObject entry = new() { ["tactic"] = RuleFields.Text(tactic, "tactic") };
            JsonArray techniques = [.. RuleFields.Items(tactic, "techniques").Select(RuleFields.Mapping).Select(Technique)];
            if (techniques.Count > 0)
            {
                entry["techniques"] = techniques;
            }

            entries.Add(entry);
        }

        string category = RuleFields.Text(template, "category");
        if (entries.Count > 0 || category.Length == 0)
        {
            return entries;
        }

        // The legacy shape: one category, which may be a tactic, and a flat list of techniques.
        List<string> legacy = [.. RuleFields.Items(template, "mitreTechniques").Select(RuleFields.Text)];
        if (Tactics.Contains(category))
        {
            JsonObject entry = new() { ["tactic"] = category };
            if (legacy.Count > 0)
            {
                entry["techniques"] = new JsonArray([.. legacy.Select(item => (JsonNode?)item)]);
            }

            return [entry];
        }

        string carried = legacy.Count > 0 ? string.Join(", ", legacy) : "none";
        notes.Add($"legacy category {Repr(category)} is not an ATT&CK tactic; techniques not carried: {carried}.");
        return [];
    }

    private static JsonNode Technique(JsonObject technique)
    {
        List<string> subs = [.. RuleFields.Items(technique, "subTechniques").Select(RuleFields.Text)];
        string name = RuleFields.Text(technique, "technique");
        return subs.Count > 0
            ? new JsonObject { ["technique"] = name, ["sub_techniques"] = new JsonArray([.. subs.Select(sub => (JsonNode?)sub)]) }
            : JsonValue.Create(name);
    }

    private static JsonObject EntityMappings(JsonObject template, List<string> notes)
    {
        JsonObject mappings = Groups(RuleFields.Mapping(template, "entityMappings"));
        if (mappings.Count > 0)
        {
            return mappings;
        }

        IReadOnlyList<JsonNode?> assets = RuleFields.Items(template, "impactedAssets");
        if (assets.Count > 0)
        {
            string kinds = string.Join(", ", assets.Select(asset => RuleFields.Text(RuleFields.Mapping(asset), "@odata.type")));
            notes.Add($"legacy impactedAssets not converted (the module uses entity_mappings); review: {kinds}.");
        }
        else
        {
            notes.Add("the rule maps no entities; the module needs at least one in entity_mappings.");
        }

        return [];
    }

    private static JsonArray DeviceGroups(JsonObject action)
    {
        JsonObject scope = RuleFields.Mapping(action, "organizationalScope");
        IReadOnlyList<JsonNode?> groups = RuleFields.Items(scope, "deviceGroups");
        if (groups.Count == 0)
        {
            groups = RuleFields.Items(scope, "scopeNames");
        }

        return [.. groups.Where(Truthy).Select(group => (JsonNode?)RuleFields.Text(group))];
    }

    // How the rule's alerts become incidents, where that is not Defender's own way.
    private static JsonObject Incident(JsonObject action, List<string> notes)
    {
        JsonObject config = RuleFields.Mapping(action, "incidentConfiguration");
        JsonObject grouping = RuleFields.Mapping(config, "alertGroupingConfiguration");
        JsonObject incident = [];
        if (RuleFields.Flag(config, "isExcludedFromIncidentCorrelation") == true)
        {
            incident["is_excluded_from_incident_correlation"] = true;
        }

        if (RuleFields.Flag(grouping, "isEnabled") != true)
        {
            return incident;
        }

        JsonObject found = [];
        foreach ((string key, string name) in new[] { ("lookbackDuration", "lookback_duration"), ("matchingMethod", "matching_method") })
        {
            if (RuleFields.Text(grouping, key).Length > 0)
            {
                found[name] = RuleFields.Text(grouping, key);
            }
        }

        if (RuleFields.Text(grouping, "matchingMethod") == "selected")
        {
            Selected(grouping, found, notes);
        }

        incident["alert_grouping"] = found;
        return incident;
    }

    // With selected: the entities, alert fields and custom fields the alerts are grouped by.
    private static void Selected(JsonObject grouping, JsonObject found, List<string> notes)
    {
        List<string> kinds = Flags(grouping, "groupByEntities");
        List<string> unknown = [.. kinds.Where(kind => !Grouping.ContainsKey(kind))];
        if (unknown.Count > 0)
        {
            notes.Add($"alerts are also grouped by {string.Join(", ", unknown)}, which has no mapping.");
        }

        List<string> entities = [.. kinds.Where(Grouping.ContainsKey).Select(kind => Grouping[kind])];
        List<string> fields = Flags(grouping, "groupByAlertFields");
        List<string> custom = [.. RuleFields.Items(grouping, "groupByCustomFields").Select(RuleFields.Text)];
        foreach ((string name, List<string> values) in new[] { ("group_by_entities", entities), ("group_by_alert_fields", fields), ("group_by_custom_fields", custom) })
        {
            if (values.Count > 0)
            {
                found[name] = new JsonArray([.. values.Select(value => (JsonNode?)value)]);
            }
        }
    }

    // Graph's several values in one text (user,machine), of which none is no value.
    private static List<string> Flags(JsonObject source, string key) =>
        [.. RuleFields.Text(source, key).Split(',').Select(name => name.Trim()).Where(name => name.Length > 0 && name != "none")];

    private static JsonObject AutomatedActions(JsonObject action, List<string> notes)
    {
        JsonObject actions = Groups(RuleFields.Mapping(action, "automatedActions"));
        if (actions.Count > 0)
        {
            notes.Add("the rule carries automated_actions: the module call needs allow_automated_actions = true.");
        }
        else if (RuleFields.Items(action, "responseActions").Count > 0)
        {
            notes.Add("legacy responseActions not converted (the module uses automated_actions); review the original rule.");
        }

        return actions;
    }

    // Entity mapping groups, or automated actions: each group snake cased, with its items' keys
    // snake cased too, and the empty ones left out.
    private static JsonObject Groups(JsonObject source)
    {
        JsonObject found = [];
        foreach ((string name, JsonNode? entries) in source.Where(pair => !pair.Key.StartsWith('@')))
        {
            JsonArray items = [];
            IEnumerable<JsonNode?> listed = entries is JsonArray list ? list : [];
            foreach (JsonObject item in listed.Select(entry => SnakeKeys(RuleFields.Mapping(entry))).Where(item => item.Count > 0))
            {
                items.Add(item);
            }

            if (items.Count > 0)
            {
                found[Snake(name)] = items;
            }
        }

        return found;
    }

    private static JsonObject SnakeKeys(JsonObject item)
    {
        JsonObject snaked = [];
        foreach ((string key, JsonNode? value) in item.Where(pair => !pair.Key.StartsWith('@') && pair.Value is not null && !IsEmptyText(pair.Value)))
        {
            snaked[Snake(key)] = value!.DeepClone();
        }

        return snaked;
    }

    // An object without Graph's @odata annotations.
    private static JsonObject Unannotated(JsonObject source)
    {
        JsonObject plain = [];
        foreach ((string key, JsonNode? value) in source.Where(pair => !pair.Key.StartsWith('@')))
        {
            plain[key] = value?.DeepClone();
        }

        return plain;
    }

    private static bool IsEmptyText(JsonNode value) => value is JsonValue scalar && scalar.GetValueKind() == JsonValueKind.String && scalar.GetValue<string>().Length == 0;

    // As Python's truth: null, false, 0, "" and empty lists and objects are false.
    private static bool Truthy(JsonNode? value) => value switch
    {
        null => false,
        JsonArray list => list.Count > 0,
        JsonObject map => map.Count > 0,
        JsonValue scalar => scalar.GetValueKind() switch
        {
            JsonValueKind.String => scalar.GetValue<string>().Length > 0,
            JsonValueKind.False or JsonValueKind.Null or JsonValueKind.Undefined => false,
            // Nothing is nearer zero than Epsilon, the smallest double above it, but zero itself.
            JsonValueKind.Number => Math.Abs(scalar.GetValue<double>()) >= double.Epsilon,
            JsonValueKind.True or JsonValueKind.Object or JsonValueKind.Array or _ => true,
        },
        _ => true,
    };

    private static string Snake(string name) => Names.TryGetValue(name, out string? known) ? known : AsciiLower(Camel().Replace(name, "_$1"));

    // category/slug.yaml: the first tactic in kebab case, and the rule's name, each reduced to
    // letters, digits and hyphens, so no name can reach outside the folder.
    // A second rule whose name makes the same file name gets its id added.
    private static string WithId(ExportedRule found)
    {
        string folder = found.Path[..(found.Path.LastIndexOf('/') + 1)];
        string stem = found.Path[folder.Length..^".yaml".Length];
        return $"{folder}{stem}-{Safe(found.Rule.Id)}.yaml";
    }

    private static string PathFor(DetectionRule rule, JsonObject spec)
    {
        string tactic = spec["alert"]?["mitre"] is JsonArray { Count: > 0 } mitre ? RuleFields.Text(mitre[0]!["tactic"]) : string.Empty;
        string category = Slug(Camel().Replace(tactic, "-$1"));
        string name = Slug(rule.DisplayName);
        string safe = Safe(rule.Id);
        return $"{(category.Length > 0 ? category : "uncategorised")}/{(name.Length > 0 ? name : $"rule-{(safe.Length > 0 ? safe : "unnamed")}")}.yaml";
    }

    private static string Slug(string text) => AsciiLower(NotWord().Replace(text, "-").Trim('-'));

    private static string Safe(string text) => NotLetterOrDigit().Replace(text, string.Empty);

    // A note for a comment: one line, whatever the rule's own text held.
    private static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string AsciiLower(string text)
    {
        StringBuilder lower = new(text.Length);
        foreach (char letter in text)
        {
            lower.Append(letter is >= 'A' and <= 'Z' ? (char)(letter + ('a' - 'A')) : letter);
        }

        return lower.ToString();
    }

    // A string as Python's repr writes it, for the notes the CLI writes with !r.
    private static string Repr(string text)
    {
        char quote = text.Contains('\'', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal) ? '"' : '\'';
        StringBuilder written = new();
        written.Append(quote);
        foreach (char letter in text)
        {
            written.Append(letter switch
            {
                '\\' => "\\\\",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                _ when letter == quote => "\\" + letter,
                < ' ' or '\x7f' => $"\\x{(int)letter:x2}",
                _ => letter.ToString(),
            });
        }

        return written.Append(quote).ToString();
    }

    [GeneratedRegex("(?<=[a-z0-9])([A-Z])")]
    private static partial Regex Camel();

    [GeneratedRegex("[^A-Za-z0-9]+")]
    private static partial Regex NotWord();

    [GeneratedRegex("[^A-Za-z0-9]")]
    private static partial Regex NotLetterOrDigit();
}
