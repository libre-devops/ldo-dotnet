using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>
/// Reads an API's answer into what an HTTP request step gives, cut to what a page can show: a list
/// as its table, of objects by their fields or of values as one column; one object as its fields;
/// any other JSON value, or text that isn't JSON, as it is; and nothing, or bytes that aren't text,
/// as said. A field holding an object or a list is shown as compact JSON. Only a table has rows, so
/// only a list meets an expectation of some.
/// </summary>
public static class ApiRows
{
    /// <summary>The most rows a table lists; the summary counts them all.</summary>
    public const int MostRows = 500;

    /// <summary>The most columns a table takes from its first row when the step names none.</summary>
    public const int MostColumns = 12;

    /// <summary>The most fields of one object shown.</summary>
    public const int MostFields = 30;

    /// <summary>The most characters of text that isn't JSON shown.</summary>
    public const int MostText = 4000;

    /// <summary>The most characters of one value shown in a cell or a field.</summary>
    public const int LongestCell = 1000;

    /// <summary>The column a list of values, rather than objects, is shown in.</summary>
    public const string ValueColumn = "value";

    /// <summary>The most characters of where the rows are, or of a column's name or path.</summary>
    public const int LongestField = 200;

    private static readonly JsonWriterOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>What a step gives for an answer.</summary>
    /// <param name="api">The API's name, as a person reads it.</param>
    /// <param name="response">The answer, taken as it came (<see cref="ReadRequest.AnswerAsIs" />).</param>
    /// <param name="rows">Where the list is in it, as property names with dots between, such as data.items; null or empty when the answer is the list, or isn't one.</param>
    /// <param name="columns">The fields of each row to show, in order, each a name or a path such as owner.name; null or none for the first row's own values.</param>
    /// <param name="expect">What the step expects of the rows.</param>
    /// <returns>Its summary, facts and table.</returns>
    /// <exception cref="ConfigException">The answer has no list where the step's rows say.</exception>
    public static StepOutcome Read(string api, ApiResponse response, string? rows, IReadOnlyList<string>? columns, ApiExpect expect)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(response);
        TextValue named = new("api", api);
        if (response.Raw is { } raw)
        {
            return Unparsed(named, raw, expect);
        }

        if (rows is { Length: > 0 })
        {
            return Find(response.Body, rows) is { ValueKind: JsonValueKind.Array } list
                ? Table(named, list, columns, expect)
                : throw new ConfigException(CoreTexts.ApisNoList.With(named, new TextValue("rows", rows)), CoreTexts.ApisNoListHint.With());
        }

        return response.Body.ValueKind switch
        {
            JsonValueKind.Array => Table(named, response.Body, columns, expect),
            JsonValueKind.Object => OneObject(named, response.Body, expect),
            JsonValueKind.Undefined or JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null => Scalar(named, response.Body, expect),
            _ => Scalar(named, response.Body, expect),
        };
    }

    /// <summary>Whether text can say where the rows are, or name a column: one line of up to 200 characters, with no spaces at its ends.</summary>
    /// <param name="path">The text, such as data.items or owner.name.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsField(string path) =>
        path is { Length: > 0 and <= LongestField } && path.Trim().Length == path.Length && !path.Any(char.IsControl);

    /// <summary>Whether text can name a column: as <see cref="IsField" />, with no comma, as the builder lists columns with commas between.</summary>
    /// <param name="name">The text, such as owner.name.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsColumn(string name) => IsField(name) && !name.Contains(',', StringComparison.Ordinal);

    /// <summary>A value by its path: property names with dots between, such as data.items, or one name as written, dots and all. Undefined when there is none.</summary>
    /// <param name="item">What to look in.</param>
    /// <param name="path">The path.</param>
    /// <returns>The value.</returns>
    public static JsonElement Find(JsonElement item, string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty(path, out JsonElement whole))
        {
            return whole;
        }

        JsonElement at = item;
        foreach (string name in path.Split('.'))
        {
            if (at.ValueKind != JsonValueKind.Object || !at.TryGetProperty(name, out JsonElement next))
            {
                return default;
            }

            at = next;
        }

        return at;
    }

    /// <summary>A value as a cell shows it: text as it is, a number or true or false as written, nothing for null, an object or a list as compact JSON; cut when long.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public static string Cell(JsonElement value) => Cut(
        value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Undefined or JsonValueKind.Null => string.Empty,
            JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.GetRawText(),
            JsonValueKind.Object or JsonValueKind.Array => Written(value),
            _ => Written(value),
        },
        LongestCell);

    // A list: by its rows' fields, named or the first row's own, or as one column of values.
    private static StepOutcome Table(TextValue api, JsonElement list, IReadOnlyList<string>? columns, ApiExpect expect)
    {
        int count = list.GetArrayLength();
        JsonElement[] shown = [.. list.EnumerateArray().Take(MostRows)];
        bool named = columns is { Count: > 0 };
        bool objects = shown.Length > 0 && shown[0].ValueKind == JsonValueKind.Object;
        List<string> names = named ? [.. columns!] : objects ? Chosen(shown[0]) : shown.Length > 0 ? [ValueColumn] : [];
        List<StepFact> facts = [];
        if (count > MostRows)
        {
            facts.Add(new StepFact(CoreTexts.ApisShowingLabel.With(), CoreTexts.ApisFirstRows.Format(new TextValue("most", MostRows), new TextValue("count", count))));
        }

        // A column named that no row has is more often a typo than a field left out.
        if (named && shown.Length > 0 && names.Where(name => shown.All(item => Find(item, name).ValueKind == JsonValueKind.Undefined)).ToList() is { Count: > 0 } missing)
        {
            facts.Add(new StepFact(CoreTexts.ApisMissingLabel.With(), string.Join(", ", missing)));
        }

        Expected(facts, expect);
        List<IReadOnlyList<string>> table = [.. shown.Select(item => Row(item, names, named || objects))];
        bool met = ApiExpects.Met(expect, count);

        // With no rows and no columns named, the columns can't be known: no table, as for a step
        // that didn't run, so a hunt given one of its columns is given an empty list.
        StepTable? result = names.Count > 0 ? new StepTable(names, table) : null;
        return new StepOutcome(met ? Counted(api, count) : Unexpected(api, count), facts, result, NeedsAttention: !met);
    }

    // The first row's own values, in its order: text, numbers, true or false and null, up to the
    // most columns; a first row of nothing but objects and lists gives those.
    private static List<string> Chosen(JsonElement first)
    {
        List<string> plain = [.. first.EnumerateObject()
            .Where(field => field.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null)
            .Select(field => field.Name)
            .Distinct(StringComparer.Ordinal)
            .Take(MostColumns)];
        return plain.Count > 0 ? plain : [.. first.EnumerateObject().Select(field => field.Name).Distinct(StringComparer.Ordinal).Take(MostColumns)];
    }

    // A row by its fields, as named; or a value of a list of values, as its one cell.
    private static List<string> Row(JsonElement item, List<string> names, bool byField) => byField ? [.. names.Select(name => Cell(Find(item, name)))] : [Cell(item)];

    // One object: its fields, as facts.
    private static StepOutcome OneObject(TextValue api, JsonElement item, ApiExpect expect)
    {
        JsonProperty[] all = [.. item.EnumerateObject()];
        List<StepFact> facts = [.. all.Take(MostFields).Select(field => new StepFact(CoreTexts.Written.With(new TextValue("text", field.Name)), Cell(field.Value)))];
        if (all.Length > MostFields)
        {
            facts.Add(new StepFact(CoreTexts.ApisShowingLabel.With(), CoreTexts.ApisFirstFields.Format(new TextValue("most", MostFields), new TextValue("count", all.Length))));
        }

        return Said(CoreTexts.ApisObject.With(api), facts, expect);
    }

    private static StepOutcome Scalar(TextValue api, JsonElement value, ApiExpect expect) =>
        Said(CoreTexts.ApisScalar.With(api), [new StepFact(CoreTexts.ApisResponseLabel.With(), Cell(value))], expect);

    // An answer that isn't JSON: nothing, bytes that aren't text (never shown), or text, cut.
    private static StepOutcome Unparsed(TextValue api, ReadOnlyMemory<byte> raw, ApiExpect expect)
    {
        ReadOnlySpan<byte> bytes = raw.Span;
        if (bytes.Trim(" \t\r\n"u8).IsEmpty)
        {
            return Said(CoreTexts.ApisEmpty.With(api), [], expect);
        }

        if (bytes.Contains((byte)0))
        {
            return Said(CoreTexts.ApisBinary.With(api, new TextValue("bytes", bytes.Length)), [], expect);
        }

        string text = Encoding.UTF8.GetString(bytes);
        List<StepFact> facts = [new StepFact(CoreTexts.ApisResponseLabel.With(), Cut(text, MostText))];
        if (text.Length > MostText)
        {
            facts.Add(new StepFact(CoreTexts.ApisShowingLabel.With(), CoreTexts.ApisFirstCharacters.Format(new TextValue("most", MostText), new TextValue("count", text.Length))));
        }

        return Said(CoreTexts.ApisNotJson.With(api), facts, expect);
    }

    // An answer with no table has no rows: an expectation of some isn't met.
    private static StepOutcome Said(Phrase summary, List<StepFact> facts, ApiExpect expect)
    {
        Expected(facts, expect);
        return new StepOutcome(summary, facts, NeedsAttention: !ApiExpects.Met(expect, 0));
    }

    private static void Expected(List<StepFact> facts, ApiExpect expect)
    {
        if (ApiExpects.Words(expect) is { } words)
        {
            facts.Add(new StepFact(CoreTexts.ApisExpectLabel.With(), words.ToString()));
        }
    }

    private static Phrase Counted(TextValue api, int count) => count switch
    {
        0 => CoreTexts.ApisRowsNone.With(api),
        1 => CoreTexts.ApisRowsOne.With(api),
        _ => CoreTexts.ApisRowsMany.With(api, new TextValue("count", count)),
    };

    private static Phrase Unexpected(TextValue api, int count) => count switch
    {
        0 => CoreTexts.ApisRowsMissing.With(api),
        1 => CoreTexts.ApisRowUnexpected.With(api),
        _ => CoreTexts.ApisRowsUnexpected.With(api, new TextValue("count", count)),
    };

    private static string Written(JsonElement value)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, Compact))
        {
            value.WriteTo(json);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    // Cut where it is long, never between the two halves of a character.
    private static string Cut(string text, int most)
    {
        if (text.Length <= most)
        {
            return text;
        }

        int end = most - 3;
        if (char.IsHighSurrogate(text[end - 1]))
        {
            end--;
        }

        return text[..end] + "...";
    }
}
