using System.Text.Json;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.MicrosoftCloud.Detections;

/// <summary>Reads a detection rule's JSON as ldo-cli's <c>core.fields</c> does: a missing or wrong field is empty, never an error.</summary>
internal static class RuleFields
{
    /// <summary>A field as text: empty when missing or null, a number or true or false as written.</summary>
    public static string Text(JsonObject data, string key) => Text(data.TryGetPropertyValue(key, out JsonNode? value) ? value : null);

    /// <summary>A value as text: empty when missing or null, a number or true or false as written.</summary>
    public static string Text(JsonNode? value) => value switch
    {
        null => string.Empty,
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.String => scalar.GetValue<string>(),
        JsonValue scalar when scalar.GetValueKind() is JsonValueKind.True or JsonValueKind.False => scalar.GetValueKind() == JsonValueKind.True ? "True" : "False",
        _ => value.ToJsonString(),
    };

    /// <summary>A field that should be an object: it, or an empty one.</summary>
    public static JsonObject Mapping(JsonObject data, string key) => Mapping(data.TryGetPropertyValue(key, out JsonNode? value) ? value : null);

    /// <summary>A value that should be an object: it, or an empty one.</summary>
    public static JsonObject Mapping(JsonNode? value) => value as JsonObject ?? [];

    /// <summary>A field that should be an array: its items, or none.</summary>
    public static IReadOnlyList<JsonNode?> Items(JsonObject data, string key) =>
        data.TryGetPropertyValue(key, out JsonNode? value) && value is JsonArray list ? [.. list] : [];

    /// <summary>A field that should be true or false, or null when it is anything else.</summary>
    public static bool? Flag(JsonObject data, string key) =>
        data.TryGetPropertyValue(key, out JsonNode? value) && value is JsonValue scalar && scalar.GetValueKind() is JsonValueKind.True or JsonValueKind.False
            ? scalar.GetValueKind() == JsonValueKind.True
            : null;
}
