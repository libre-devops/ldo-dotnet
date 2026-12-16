using System.Globalization;
using System.Text.Json;

namespace LibreDevOps.Ldo.Core.Fields;

/// <summary>
/// Reads fields out of a service's JSON the same way in every model. Services leave fields out,
/// send null, and now and then send another type than they document: a missing or odd value
/// becomes a plain default, never an exception, and never the word null in a table.
/// </summary>
public static class JsonFields
{
    private static readonly JsonElement EmptyObject = JsonDocument.Parse("{}").RootElement.Clone();

    /// <summary>A field as text: empty when it is missing or null, and a number or true or false as it was written.</summary>
    /// <param name="item">The object to read from. Anything that is not an object has no fields.</param>
    /// <param name="name">The field's name, matched exactly.</param>
    /// <returns>The text.</returns>
    public static string Text(JsonElement item, string name) => Field(item, name) switch
    {
        { ValueKind: JsonValueKind.String } value => value.GetString() ?? string.Empty,
        { ValueKind: JsonValueKind.Undefined or JsonValueKind.Null } => string.Empty,
        JsonElement value => value.GetRawText(),
    };

    /// <summary>A field that should be an object: it, or an empty object.</summary>
    /// <param name="item">The object to read from.</param>
    /// <param name="name">The field's name.</param>
    /// <returns>The object.</returns>
    public static JsonElement Mapping(JsonElement item, string name) =>
        Field(item, name) is { ValueKind: JsonValueKind.Object } value ? value : EmptyObject;

    /// <summary>A field that should be an array: its items, or none.</summary>
    /// <param name="item">The object to read from.</param>
    /// <param name="name">The field's name.</param>
    /// <returns>The items.</returns>
    public static IReadOnlyList<JsonElement> Items(JsonElement item, string name) =>
        Field(item, name) is { ValueKind: JsonValueKind.Array } value ? [.. value.EnumerateArray()] : [];

    /// <summary>A field that should be true or false: it, or null for anything else.</summary>
    /// <param name="item">The object to read from.</param>
    /// <param name="name">The field's name.</param>
    /// <returns>The value, or null.</returns>
    public static bool? Flag(JsonElement item, string name) => Field(item, name).ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Undefined or JsonValueKind.Object or JsonValueKind.Array or JsonValueKind.String or JsonValueKind.Number or JsonValueKind.Null => null,
        _ => null,
    };

    /// <summary>A field that should be a number: it, a string of digits as some services send, or null.</summary>
    /// <param name="item">The object to read from.</param>
    /// <param name="name">The field's name.</param>
    /// <returns>The value, or null.</returns>
    public static double? Number(JsonElement item, string name) => Field(item, name) switch
    {
        { ValueKind: JsonValueKind.Number } value => value.GetDouble(),
        { ValueKind: JsonValueKind.String } value when value.GetString()?.Trim() is { Length: > 0 } digits && digits.All(char.IsAsciiDigit) =>
            double.Parse(digits, CultureInfo.InvariantCulture),
        _ => null,
    };

    /// <summary>A field that should be a date and time: it in UTC, or null when it is missing, cannot be read, or is a date Microsoft writes for not known.</summary>
    /// <param name="item">The object to read from.</param>
    /// <param name="name">The field's name.</param>
    /// <returns>The time, or null.</returns>
    /// <remarks>A time with no offset is taken as UTC. Microsoft writes 0001-01-01, and from Windows 1601-01-01, for not known: any year before 1900 is.</remarks>
    public static DateTimeOffset? When(JsonElement item, string name)
    {
        if (Field(item, name) is not { ValueKind: JsonValueKind.String } value
            || !DateTimeOffset.TryParse(value.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset when))
        {
            return null;
        }

        return when.Year < 1900 ? null : when;
    }

    private static JsonElement Field(JsonElement item, string name) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out JsonElement value) ? value : default;
}
