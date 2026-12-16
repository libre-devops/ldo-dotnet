using System.Globalization;
using System.Text;

namespace LibreDevOps.Ldo.Core.Words;

/// <summary>One piece of text a person can see, with named places for values.</summary>
/// <param name="id">The id by which code, XAML and tests name this text.</param>
/// <param name="template">The text, with each place written as a name between braces.</param>
/// <param name="plural">The text for a count other than one, if it differs.</param>
/// <param name="kind">What the text is for.</param>
public sealed class TextEntry(string id, string template, string? plural = null, TextKind kind = TextKind.Sentence)
{
    /// <summary>The id by which code, XAML and tests name this text.</summary>
    public string Id { get; } = id;

    /// <summary>The text, with each place written as a name between braces.</summary>
    public string Template { get; } = template;

    /// <summary>The text for a count other than one, or null when it is the same.</summary>
    public string? Plural { get; } = plural;

    /// <summary>What the text is for.</summary>
    public TextKind Kind { get; } = kind;

    /// <summary>Gives the text with its places filled.</summary>
    /// <param name="values">A value for every place in the template.</param>
    /// <returns>The filled text.</returns>
    /// <exception cref="ArgumentException">The template has a place that no value fills.</exception>
    public string Format(params ReadOnlySpan<TextValue> values) => Fill(Template, values, null);

    /// <summary>Gives the text for a count: the plural unless the count is one. A place named count is filled with it.</summary>
    /// <param name="count">How many.</param>
    /// <param name="values">A value for every other place.</param>
    /// <returns>The filled text.</returns>
    /// <exception cref="ArgumentException">The text has a place that no value fills.</exception>
    public string FormatCount(int count, params ReadOnlySpan<TextValue> values) =>
        Fill(count == 1 || Plural is null ? Template : Plural, values, count);

    /// <summary>Pairs the text with its values without filling it yet: what an error carries.</summary>
    /// <param name="values">A value for every place in the template.</param>
    /// <returns>The text and its values.</returns>
    public Phrase With(params ReadOnlySpan<TextValue> values) => new(this, values.ToArray());

    /// <summary>Gives the template, unfilled.</summary>
    /// <returns>The template.</returns>
    public override string ToString() => Template;

    private static string Shown(object? value) => value switch
    {
        null => string.Empty,
        string text => text,
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    private string Fill(string text, ReadOnlySpan<TextValue> values, int? count)
    {
        StringBuilder filled = new(text.Length + 16);
        int position = 0;
        while (position < text.Length)
        {
            int open = text.IndexOf('{', position);
            if (open < 0)
            {
                filled.Append(text, position, text.Length - position);
                break;
            }

            int close = text.IndexOf('}', open);
            if (close < 0)
            {
                throw new FormatException($"The text '{Id}' opens a place that it never closes.");
            }

            filled.Append(text, position, open - position);
            filled.Append(ValueFor(text[(open + 1)..close], values, count));
            position = close + 1;
        }

        return filled.ToString();
    }

    private string ValueFor(string name, ReadOnlySpan<TextValue> values, int? count)
    {
        foreach (TextValue value in values)
        {
            if (value.Name == name)
            {
                return Shown(value.Value);
            }
        }

        if (count is int number && name == "count")
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }

        throw new ArgumentException($"The text '{Id}' needs a value named '{name}'.", nameof(values));
    }
}
