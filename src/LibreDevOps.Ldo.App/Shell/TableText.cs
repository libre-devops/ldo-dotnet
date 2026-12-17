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

    /// <summary>
    /// The table in Markdown: a line of column names, a line under them, and a line for each row.
    /// Each cell is made safe with <see cref="MarkdownSafe"/>, so what a hunt found reads as it is.
    /// </summary>
    /// <param name="columns">The column names.</param>
    /// <param name="rows">The rows, a cell for each column.</param>
    /// <returns>The text, each line ended.</returns>
    public static string Markdown(IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        StringBuilder text = new();
        _ = text.Append("| ").AppendJoin(" | ", columns.Select(MarkdownSafe)).AppendLine(" |");
        _ = text.Append('|').AppendJoin('|', columns.Select(_ => " --- ")).AppendLine("|");
        foreach (IReadOnlyList<string> row in rows)
        {
            _ = text.Append("| ").AppendJoin(" | ", row.Select(MarkdownSafe)).AppendLine(" |");
        }

        return text.ToString();
    }

    /// <summary>
    /// Text that reads as itself in Markdown: on one line, with every character Markdown would act
    /// on escaped, so a value from a tenant can never become a link, emphasis, HTML or a new cell,
    /// nor, at the start of a line, a heading, a list or a quote.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text, safe to put anywhere in a Markdown line.</returns>
    public static string MarkdownSafe(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string flat = Flat(text);
        StringBuilder safe = new(flat.Length + 8);
        int digits = flat.TakeWhile(char.IsAsciiDigit).Count();
        for (int at = 0; at < flat.Length; at++)
        {
            char each = flat[at];
            bool acts = MarkdownActs.Contains(each, StringComparison.Ordinal)
                || (at == 0 && LineStartActs.Contains(each, StringComparison.Ordinal))
                || (at == digits && digits > 0 && each is '.' or ')');
            _ = acts ? safe.Append('\\').Append(each) : safe.Append(each);
        }

        return safe.ToString();
    }

    // What Markdown acts on anywhere in a line; CommonMark lets any ASCII punctuation be escaped with a backslash.
    private const string MarkdownActs = "\\`*_[]<>|~&";

    // What it acts on only at the start of a line: a heading, a list, a quote, a rule.
    private const string LineStartActs = "#-+=";

    private static string Flat(string cell) => cell.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

    private static string CsvCell(string cell)
    {
        string safe = cell.Length > 0 && cell[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + cell : cell;
        return safe.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? "\"" + safe.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : safe;
    }
}
