using System.Text.Json;

namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>One column of an Advanced Hunting table.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Type">Its Kusto type: string, datetime, long, dynamic and so on.</param>
public sealed record TableColumn(string Name, string Type);

/// <summary>One Advanced Hunting table and its columns, in order.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Columns">Its columns.</param>
public sealed record HuntingTable(string Name, IReadOnlyList<TableColumn> Columns)
{
    /// <summary>Whether it has a column of a name, spelt exactly.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it has.</returns>
    public bool Has(string name) => Columns.Any(column => column.Name == name);
}

/// <summary>
/// Defender XDR's Advanced Hunting tables, as Microsoft's reference lists them
/// (https://learn.microsoft.com/en-us/defender-xdr/advanced-hunting-schema-tables): each table's
/// columns and types. The file is a byte copy of the one ldo-cli ships, which says when it was read
/// and how it was made; the two change together.
/// </summary>
public static class DefenderTables
{
    private static readonly Lazy<IReadOnlyList<HuntingTable>> Shipped = new(Load);

    /// <summary>The tables, in the file's order.</summary>
    public static IReadOnlyList<HuntingTable> All => Shipped.Value;

    /// <summary>Reads a file of the shipped file's shape: <c>{"tables": {name: {column: type}}}</c>.</summary>
    /// <param name="json">The file's text.</param>
    /// <returns>The tables, in order.</returns>
    /// <exception cref="JsonException">It is not of that shape.</exception>
    public static IReadOnlyList<HuntingTable> Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("tables", out JsonElement tables)
            || tables.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The file has no tables.");
        }

        List<HuntingTable> read = [];
        foreach (JsonProperty table in tables.EnumerateObject())
        {
            if (table.Value.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException($"The table {table.Name} has no columns.");
            }

            read.Add(new HuntingTable(table.Name, [.. table.Value.EnumerateObject().Select(Column)]));
        }

        return read;
    }

    private static TableColumn Column(JsonProperty column) =>
        column.Value.ValueKind == JsonValueKind.String
            ? new TableColumn(column.Name, column.Value.GetString() ?? string.Empty)
            : throw new JsonException($"The column {column.Name} has no type.");

    private static IReadOnlyList<HuntingTable> Load()
    {
        using Stream stream = typeof(DefenderTables).Assembly.GetManifestResourceStream("defender-tables.json")
            ?? throw new InvalidOperationException("The Defender tables are not in the assembly.");
        using StreamReader reader = new(stream);
        return Parse(reader.ReadToEnd());
    }
}
