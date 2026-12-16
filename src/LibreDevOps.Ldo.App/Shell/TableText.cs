using System.Text;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// A table as text to take elsewhere: tab-separated for the clipboard, and CSV for a file. Both
/// start with a line of column names.
/// </summary>
public static class TableText
{
    /// <summary>The table with a tab between cells and a line for each row, for pasting. A tab or a line break inside a cell becomes a space, so it cannot split the cell.</summary>
    /// <param name="columns">The column names.</param>
    /// <param name="rows">The rows, a cell for each column.</param>
    /// <returns>The text.</returns>
    public static string Tsv(IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        StringBuilder text = new();
        _ = text.AppendJoin('\t', columns.Select(Flat));
        foreach (IReadOnlyList<string> row in rows)
        {
            _ = text.AppendLine().AppendJoin('\t', row.Select(Flat));
        }

        return text.ToString();
    }

    /// <summary>
    /// The table as CSV (RFC 4180): a cell holding a comma, a quote or a line break is quoted, a
    /// quote inside doubled, and lines end with CR LF. A cell that a spreadsheet would read as a
    /// formula (starting with =, +, -, @, a tab or a carriage return) gets a ' in front, so opening
    /// the file never runs what a hunt found.
    /// </summary>
    /// <param name="columns">The column names.</param>
    /// <param name="rows">The rows, a cell for each column.</param>
    /// <returns>The text.</returns>
    public static string Csv(IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        StringBuilder text = new();
        _ = text.AppendJoin(',', columns.Select(CsvCell)).Append("\r\n");
        foreach (IReadOnlyList<string> row in rows)
        {
            _ = text.AppendJoin(',', row.Select(CsvCell)).Append("\r\n");
        }

        return text.ToString();
    }

    private static string Flat(string cell) => cell.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

    private static string CsvCell(string cell)
    {
        string safe = cell.Length > 0 && cell[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + cell : cell;
        return safe.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? "\"" + safe.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : safe;
    }
}
