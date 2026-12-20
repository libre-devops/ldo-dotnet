using System.Text.Json;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A table of plain text: a header row of the column names, then a row for each row of values. Each
/// cell is one paragraph, and an empty value is a paragraph with nothing in it.
/// </summary>
public sealed class AdfTable : AdfBlock
{
    /// <summary>Makes the table.</summary>
    /// <param name="columns">The column names, in order: at least one.</param>
    /// <param name="rows">The rows, each with one value for each column.</param>
    /// <exception cref="ArgumentException">There is no column, or a row hasn't one value for each.</exception>
    public AdfTable(IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        if (columns.Count == 0 || columns.Any(column => column is null))
        {
            throw new ArgumentException("A table has at least one column, each with a name.", nameof(columns));
        }

        if (rows.Any(row => row is null || row.Count != columns.Count || row.Any(value => value is null)))
        {
            throw new ArgumentException("A table's rows have one value for each column.", nameof(rows));
        }

        Columns = [.. columns];
        Rows = [.. rows.Select(Copied)];
    }

    /// <summary>The column names, in order.</summary>
    public IReadOnlyList<string> Columns { get; }

    /// <summary>The rows, each with one value for each column.</summary>
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; }

    /// <inheritdoc />
    internal override void Write(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteString("type", "table");
        json.WriteStartObject("attrs");
        json.WriteBoolean("isNumberColumnEnabled", false);
        json.WriteString("layout", "default");
        json.WriteEndObject();
        json.WriteStartArray("content");
        WriteRow(json, "tableHeader", Columns);
        foreach (IReadOnlyList<string> row in Rows)
        {
            WriteRow(json, "tableCell", row);
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    // A row of cells of one kind, each holding its value as one paragraph.
    private static void WriteRow(Utf8JsonWriter json, string cell, IReadOnlyList<string> values)
    {
        json.WriteStartObject();
        json.WriteString("type", "tableRow");
        json.WriteStartArray("content");
        foreach (string value in values)
        {
            json.WriteStartObject();
            json.WriteString("type", cell);
            json.WriteStartArray("content");
            new AdfParagraph(value).Write(json);
            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    // A row as a copy of its own, so the table never changes with the list it was made from.
    private static IReadOnlyList<string> Copied(IReadOnlyList<string> row) => [.. row];
}
