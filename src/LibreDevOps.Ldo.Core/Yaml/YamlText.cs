using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Core.Yaml;

/// <summary>
/// JSON-shaped data as YAML, as ldo-cli's <c>core/yaml_text.py</c> writes it, so that a file either
/// writes is the same file. Only what JSON can hold is written, in block style. A string is left
/// plain only when no YAML reader could take it for anything else: yes, no, null, 1.0, 2026-09-24,
/// @odata.context and "a: b" are all quoted, as JSON strings, which YAML reads the same way. A
/// multi-line string becomes a literal block.
/// </summary>
public static partial class YamlText
{
    // Words YAML 1.1 or 1.2 readers take for booleans or null, in any case.
    private static readonly HashSet<string> Words = new(StringComparer.Ordinal)
    {
        "TRUE", "FALSE", "YES", "NO", "ON", "OFF", "Y", "N", "NULL", "NONE", "NAN", "INF",
    };

    /// <summary>A value as a YAML document, ending in a line break.</summary>
    /// <param name="data">The value; null is written as null.</param>
    /// <param name="indent">How far each level is indented.</param>
    /// <returns>The document.</returns>
    /// <remarks>The last line break matters: a literal block last in the document keeps its own final line break only when the document ends with one.</remarks>
    public static string Write(JsonNode? data, int indent = 2) => string.Join('\n', Node(data, 0, Math.Max(indent, 1))) + "\n";

    // The lines for a value standing alone, at a level of spaces.
    private static List<string> Node(JsonNode? value, int level, int indent)
    {
        string pad = new(' ', level);
        List<string> lines = [];
        if (value is JsonObject { Count: > 0 } map)
        {
            foreach (KeyValuePair<string, JsonNode?> entry in map)
            {
                lines.AddRange(Entry($"{pad}{Quoted(entry.Key)}:", entry.Value, level, indent));
            }

            return lines;
        }

        if (value is JsonArray { Count: > 0 } list)
        {
            foreach (JsonNode? item in list)
            {
                lines.AddRange(Item(item, level, indent));
            }

            return lines;
        }

        List<string> scalar = Scalar(value);
        lines.Add(pad + scalar[0]);
        lines.AddRange(Indented(scalar.Skip(1), level + indent));
        return lines;
    }

    // "key:" followed by its value: on the same line, or nested below it.
    private static List<string> Entry(string head, JsonNode? value, int level, int indent)
    {
        if (Nests(value))
        {
            return [head, .. Node(value, level + indent, indent)];
        }

        List<string> scalar = Scalar(value);
        return [$"{head} {scalar[0]}", .. Indented(scalar.Skip(1), level + indent)];
    }

    // "- " followed by an item; a nested object or array starts on the same line.
    private static List<string> Item(JsonNode? value, int level, int indent)
    {
        string dash = new string(' ', level) + "-";
        if (Nests(value))
        {
            List<string> inner = Node(value, level + 2, indent);
            return [dash + " " + inner[0].TrimStart(), .. inner.Skip(1)];
        }

        List<string> scalar = Scalar(value);
        return [$"{dash} {scalar[0]}", .. Indented(scalar.Skip(1), level + 2)];
    }

    // A block's lines at a level; blank ones stay empty, with no trailing spaces.
    private static IEnumerable<string> Indented(IEnumerable<string> lines, int level) =>
        lines.Select(line => line.Length > 0 ? new string(' ', level) + line : string.Empty);

    private static bool Nests(JsonNode? value) => value is JsonObject { Count: > 0 } or JsonArray { Count: > 0 };

    // A scalar's lines: one, or a block's header and its lines, each without the indent.
    private static List<string> Scalar(JsonNode? value)
    {
        if (value is null)
        {
            return ["null"];
        }

        if (value is JsonObject or JsonArray)
        {
            return [value is JsonObject ? "{}" : "[]"];
        }

        // A value read from JSON and one made in code are read alike, by their kind.
        JsonValueKind kind = value.GetValueKind();
        string text = kind == JsonValueKind.String ? value.GetValue<string>() : value.ToJsonString();
        return kind switch
        {
            JsonValueKind.True => ["true"],
            JsonValueKind.False => ["false"],
            JsonValueKind.Null => ["null"],
            JsonValueKind.Number => [Number(text)],
            JsonValueKind.String or JsonValueKind.Undefined or JsonValueKind.Object or JsonValueKind.Array or _ => Block(text) ?? [Quoted(text)],
        };
    }

    // A whole number as JSON writes it; any other as Python's repr writes a float, as ldo-cli
    // does, with a point before any exponent, since YAML 1.1 wants one: 1e-07 is 1.0e-07.
    // Nothing is nearer zero than Epsilon, the smallest double above it, but zero itself, either sign.
    private static bool IsZero(double value) => Math.Abs(value) < double.Epsilon;

    private static string Number(string raw)
    {
        if (raw.All(letter => char.IsAsciiDigit(letter) || letter == '-') && long.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long whole))
        {
            return whole.ToString(CultureInfo.InvariantCulture);
        }

        double value = double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
        // IsNegative is true of -0.0 too, which Python writes with its sign.
        string sign = double.IsNegative(value) ? "-" : string.Empty;
        if (IsZero(value))
        {
            return sign + "0.0";
        }

        (string digits, int exponent) = Shortest(Math.Abs(value));
        if (exponent is >= -4 and < 16)
        {
            return sign + Fixed(digits, exponent);
        }

        string mantissa = digits.Length > 1 ? $"{digits[0]}.{digits[1..]}" : $"{digits}.0";
        return $"{sign}{mantissa}e{(exponent < 0 ? '-' : '+')}{Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture)}";
    }

    // The shortest digits that read back as the number, and the power of ten of the first.
    private static (string Digits, int Exponent) Shortest(double value)
    {
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int marker = text.IndexOf('E', StringComparison.Ordinal);
        int power = marker < 0 ? 0 : int.Parse(text[(marker + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        string mantissa = marker < 0 ? text : text[..marker];
        int point = mantissa.IndexOf('.', StringComparison.Ordinal);
        string whole = point < 0 ? mantissa : mantissa[..point];
        string all = whole + (point < 0 ? string.Empty : mantissa[(point + 1)..]);
        string significant = all.TrimStart('0');
        int exponent = whole.Length + power - (all.Length - significant.Length) - 1;
        string digits = significant.TrimEnd('0');
        return (digits.Length > 0 ? digits : "0", exponent);
    }

    // Digits written out in full, with a point and at least one digit after it.
    private static string Fixed(string digits, int exponent)
    {
        if (exponent < 0)
        {
            return "0." + new string('0', -exponent - 1) + digits;
        }

        string whole = digits.Length > exponent + 1 ? digits[..(exponent + 1)] : digits.PadRight(exponent + 1, '0');
        string fraction = digits.Length > exponent + 1 ? digits[(exponent + 1)..] : "0";
        return $"{whole}.{fraction}";
    }

    /// <summary>A string plain when that reads back as the same string, else quoted as JSON quotes it.</summary>
    /// <param name="text">The string.</param>
    /// <returns>It, as YAML.</returns>
    public static string Quoted(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (Plain().IsMatch(text) && !Words.Contains(text.ToUpperInvariant()))
        {
            return text;
        }

        StringBuilder quoted = new("\"");
        for (int at = 0; at < text.Length; at++)
        {
            char letter = text[at];
            if (char.IsHighSurrogate(letter) && at + 1 < text.Length && char.IsLowSurrogate(text[at + 1]))
            {
                quoted.Append(letter).Append(text[++at]);
                continue;
            }

            quoted.Append(Escaped(letter));
        }

        return quoted.Append('"').ToString();
    }

    // A character as Python's json.dumps writes it, without escaping what is not ASCII, and with
    // what YAML will not take inside a quoted string escaped too: C1 controls, the line and
    // paragraph separators, byte order marks, non-characters and lone surrogates.
    private static string Escaped(char letter) => letter switch
    {
        '"' => "\\\"",
        '\\' => "\\\\",
        '\n' => "\\n",
        '\r' => "\\r",
        '\t' => "\\t",
        '\b' => "\\b",
        '\f' => "\\f",
        < ' ' or (>= '\x7f' and <= '\x9f') or '\x2028' or '\x2029' or '\xfeff' or '\xfffe' or '\xffff' => $"\\u{(int)letter:x4}",
        _ when char.IsSurrogate(letter) => $"\\u{(int)letter:x4}",
        _ => letter.ToString(),
    };

    // A multi-line string as a literal block, or null when it cannot be one. A block must not
    // start with a space (a reader would take that for the indent), holds no controls but tab,
    // and has no line ending in a space or tab, which would be invisible.
    private static List<string>? Block(string text)
    {
        if (!text.Contains('\n', StringComparison.Ordinal) || Control().IsMatch(text) || text.StartsWith(' ') || text.StartsWith('\n'))
        {
            return null;
        }

        string body = text.TrimEnd('\n');
        int trailing = text.Length - body.Length;
        string chomp = trailing switch
        {
            0 => "|-",
            1 => "|",
            _ => "|+",
        };
        List<string> lines = [.. body.Split('\n'), .. Enumerable.Repeat(string.Empty, trailing > 1 ? trailing - 1 : 0)];
        return lines.Any(line => line.EndsWith(' ') || line.EndsWith('\t')) ? null : [chomp, .. lines];
    }

    // Plain only when it starts with a letter or underscore and holds nothing YAML reads
    // specially; single spaces between words are fine.
    [GeneratedRegex(@"^[A-Za-z_][\w.\-/+@]*(?: [\w.\-/+@]+)*\z")]
    private static partial Regex Plain();

    // Characters that make a string unsafe for a literal block: controls other than tab.
    [GeneratedRegex("[\\x00-\\x08\\x0b-\\x1f\\x7f\\u0085\\u2028\\u2029\\ufeff]")]
    private static partial Regex Control();
}
