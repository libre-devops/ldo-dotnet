using System.Globalization;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Settings;

/// <summary>
/// One object of the settings file, named as the CLI's config names its tables
/// (<c>microsoft.profiles.prod</c>). Each vendor reads its own table through one of these, and
/// every problem names the key in full, so a person can find it in the file.
/// </summary>
public sealed class SettingsTable
{
    private readonly JsonElement element;

    internal SettingsTable(string file, string name, JsonElement element)
    {
        File = file;
        Name = name;
        this.element = element;
    }

    /// <summary>The file the table is in.</summary>
    public string File { get; }

    /// <summary>The table's name in full, such as microsoft.profiles.prod; empty for the file's top level.</summary>
    public string Name { get; }

    /// <summary>The table's own name, the last part of <see cref="Name" />.</summary>
    public string Key => Name[(Name.LastIndexOf('.') + 1)..];

    /// <summary>Refuses any key but these, so a typo fails loudly.</summary>
    /// <param name="keys">The keys that are read.</param>
    /// <param name="letBe">Keys another tool reads, which are allowed and not read.</param>
    /// <exception cref="ConfigException">The table has another key.</exception>
    public void AllowOnly(IReadOnlyCollection<string> keys, IReadOnlyCollection<string>? letBe = null)
    {
        ArgumentNullException.ThrowIfNull(keys);
        foreach (JsonProperty field in element.EnumerateObject())
        {
            if (!keys.Contains(field.Name) && letBe?.Contains(field.Name) != true)
            {
                throw new ConfigException(
                    CoreTexts.SettingsUnknownKey.With(new TextValue("path", File), new TextValue("key", Full(field.Name))),
                    CoreTexts.SettingsUnknownKeyHint.With());
            }
        }
    }

    /// <summary>A text value, or null when the key is not there.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The text.</returns>
    /// <exception cref="ConfigException">The value is not text.</exception>
    public string? Text(string key) => Value(key) is { } value
        ? value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : throw Wrong(key, "text")
        : null;

    /// <summary>A text value the table must have.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The text.</returns>
    /// <exception cref="ConfigException">The key is not there, or its value is not text.</exception>
    public string Required(string key) => Text(key) ?? throw new ConfigException(
        CoreTexts.SettingsMissing.With(new TextValue("table", Shown), new TextValue("key", key)),
        CoreTexts.SettingsFixHint.With());

    /// <summary>One of a set of words, or null when the key is not there.</summary>
    /// <param name="key">The key.</param>
    /// <param name="choices">The words it may be.</param>
    /// <returns>The word.</returns>
    /// <exception cref="ConfigException">The value is not one of them.</exception>
    public string? OneOf(string key, IReadOnlyList<string> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        string? word = Text(key);
        return word is null || choices.Contains(word) ? word : throw Wrong(key, Joined(choices));
    }

    /// <summary>A GUID, written as .NET writes one (lower case), or null when the key is not there.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The GUID.</returns>
    /// <exception cref="ConfigException">The value is not a GUID.</exception>
    public string? Id(string key)
    {
        string? text = Text(key);
        return text switch
        {
            null => null,
            _ when Guids.IsGuid(text) => Guid.Parse(text.Trim(), CultureInfo.InvariantCulture).ToString("D", CultureInfo.InvariantCulture),
            _ => throw Wrong(key, "a GUID"),
        };
    }

    /// <summary>An https address, or null when the key is not there.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The address.</returns>
    /// <exception cref="ConfigException">The value is not an absolute https address.</exception>
    public Uri? Https(string key)
    {
        string? text = Text(key);
        if (text is null)
        {
            return null;
        }

        return Uri.TryCreate(text.Trim(), UriKind.Absolute, out Uri? address) && address.Scheme == Uri.UriSchemeHttps
            ? address
            : throw Wrong(key, "an https address");
    }

    /// <summary>True or false, or null when the key is not there.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The flag.</returns>
    /// <exception cref="ConfigException">The value is neither.</exception>
    public bool? Flag(string key)
    {
        if (Value(key) is not { } value)
        {
            return null;
        }

        return value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : throw Wrong(key, "true or false");
    }

    /// <summary>A list of text under a key, or null when there is none.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The list.</returns>
    /// <exception cref="ConfigException">It is not a list of text.</exception>
    public IReadOnlyList<string>? TextList(string key)
    {
        if (Value(key) is not { } value)
        {
            return null;
        }

        return AllText(value) ? [.. value.EnumerateArray().Select(item => item.GetString() ?? string.Empty)] : throw Wrong(key, "a list of text");
    }

    /// <summary>Text under a key written as one string, or as a list of lines joined by line breaks; null when there is none.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The text.</returns>
    /// <exception cref="ConfigException">It is neither.</exception>
    public string? Lines(string key)
    {
        if (Value(key) is not { } value)
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? string.Empty;
        }

        return AllText(value) ? string.Join('\n', value.EnumerateArray().Select(item => item.GetString())) : throw Wrong(key, "text, or a list of lines");
    }

    /// <summary>A list of tables under a key, each named by its place, such as steps[0]; null when there is none.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The tables.</returns>
    /// <exception cref="ConfigException">It is not a list, or an item in it is not an object.</exception>
    public IReadOnlyList<SettingsTable>? TableList(string key)
    {
        if (Value(key) is not { } value)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Array)
        {
            throw Wrong(key, "a list of objects");
        }

        List<SettingsTable> tables = [];
        foreach (JsonElement item in value.EnumerateArray())
        {
            tables.Add(Child($"{key}[{tables.Count}]", item));
        }

        return tables;
    }

    /// <summary>A table inside this one, or null when the key is not there.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The table.</returns>
    /// <exception cref="ConfigException">The value is not an object.</exception>
    public SettingsTable? Table(string key) => Value(key) is { } value ? Child(key, value) : null;

    /// <summary>Every value of this table as a table of its own, in the file's order: a table of profiles, for one.</summary>
    /// <returns>The tables.</returns>
    /// <exception cref="ConfigException">A value is not an object, or a key is there twice.</exception>
    public IReadOnlyList<SettingsTable> Tables()
    {
        List<SettingsTable> tables = [];
        foreach (JsonProperty field in element.EnumerateObject())
        {
            if (tables.Any(table => table.Key == field.Name))
            {
                throw new ConfigException(CoreTexts.SettingsTwice.With(new TextValue("key", Full(field.Name))), CoreTexts.SettingsFixHint.With());
            }

            tables.Add(Child(field.Name, field.Value));
        }

        return tables;
    }

    /// <summary>Every value of this table as text, by its key, in the file's order: a request's query, for one.</summary>
    /// <returns>The keys and their text.</returns>
    /// <exception cref="ConfigException">A value is not text, or a key is there twice.</exception>
    public IReadOnlyList<KeyValuePair<string, string>> Texts()
    {
        List<KeyValuePair<string, string>> pairs = [];
        foreach (JsonProperty field in element.EnumerateObject())
        {
            if (pairs.Any(pair => pair.Key == field.Name))
            {
                throw new ConfigException(CoreTexts.SettingsTwice.With(new TextValue("key", Full(field.Name))), CoreTexts.SettingsFixHint.With());
            }

            pairs.Add(new(field.Name, field.Value.ValueKind == JsonValueKind.String ? field.Value.GetString() ?? string.Empty : throw Wrong(field.Name, "text")));
        }

        return pairs;
    }

    /// <summary>The problem of a value of the wrong shape, for a reader that checks more than these do.</summary>
    /// <param name="key">The key.</param>
    /// <param name="shape">What it should be, such as "a GUID".</param>
    /// <returns>The problem, to throw.</returns>
    public ConfigException Wrong(string key, string shape) => new(
        CoreTexts.SettingsBadField.With(new TextValue("key", Full(key)), new TextValue("shape", shape)),
        CoreTexts.SettingsFixHint.With());

    internal static SettingsTable Root(string file, JsonElement element) => element.ValueKind == JsonValueKind.Object
        ? new SettingsTable(file, string.Empty, element)
        : throw NotTable(file, string.Empty);

    private string Shown => Name.Length == 0 ? CoreTexts.SettingsTopLevel.Format() : Name;

    private string Full(string key) => Name.Length == 0 ? key : $"{Name}.{key}";

    private JsonElement? Value(string key) => element.TryGetProperty(key, out JsonElement value) ? value : null;

    private SettingsTable Child(string key, JsonElement value) => value.ValueKind == JsonValueKind.Object
        ? new SettingsTable(File, Full(key), value)
        : throw NotTable(File, Full(key));

    private static bool AllText(JsonElement value) =>
        value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.String);

    private static ConfigException NotTable(string file, string name) => new(
        CoreTexts.SettingsNotTable.With(new TextValue("path", file), new TextValue("table", name.Length == 0 ? CoreTexts.SettingsTopLevel.Format() : name)),
        CoreTexts.SettingsFixHint.With());

    private static string Joined(IReadOnlyList<string> choices) => choices.Count == 1
        ? choices[0]
        : $"{string.Join(", ", choices.Take(choices.Count - 1))} or {choices[^1]}";
}
