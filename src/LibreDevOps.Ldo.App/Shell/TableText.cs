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
    /// A column name is made safe with <see cref="MarkdownSafe"/>, and each cell is a code span
    /// (<see cref="MarkdownCode"/>), so what a hunt found reads exactly as it is.
    /// </summary>
    /// <param name="columns">The column names.</param>
    /// <param name="rows">The rows, a cell for each column.</param>
    /// <returns>The text, each line ended.</returns>
    public static string Markdown(IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<string>> rows) => Markdown(columns, rows, MarkdownCode);

    /// <summary>
    /// The table in Markdown: a line of column names, a line under them, and a line for each row,
    /// with each cell written as <paramref name="cell"/> writes it.
    /// </summary>
    /// <param name="columns">The column names, made safe with <see cref="MarkdownSafe"/>.</param>
    /// <param name="rows">The rows, a cell for each column.</param>
    /// <param name="cell">Writes a cell: <see cref="MarkdownCode"/> for values, <see cref="MarkdownSafe"/> for sentences.</param>
    /// <returns>The text, each line ended.</returns>
    public static string Markdown(IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<string>> rows, Func<string, string> cell)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(cell);
        StringBuilder text = new();
        _ = text.Append("| ").AppendJoin(" | ", columns.Select(MarkdownSafe)).AppendLine(" |");
        _ = text.Append('|').AppendJoin('|', columns.Select(_ => " --- ")).AppendLine("|");
        foreach (IReadOnlyList<string> row in rows)
        {
            _ = text.Append("| ").AppendJoin(" | ", row.Select(cell)).AppendLine(" |");
        }

        return text.ToString();
    }

    /// <summary>
    /// A value as a code span in a Markdown table cell, drawn exactly as it is: inside a code span,
    /// GitHub-style Markdown makes nothing a link, emphasis or HTML. The value is put on one line,
    /// a | is escaped, as a table needs even inside a code span, and the span is fenced with one
    /// backtick more than the longest run of them inside it. A value of only spaces is left empty.
    /// </summary>
    /// <param name="text">The value.</param>
    /// <returns>The code span, or an empty string.</returns>
    public static string MarkdownCode(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string flat = Flat(text).Replace("|", "\\|", StringComparison.Ordinal);
        if (flat.Trim(' ').Length == 0)
        {
            return string.Empty;
        }

        int longest = 0;
        for (int at = 0, run = 0; at < flat.Length; at++)
        {
            run = flat[at] == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        // A span loses one space at each end when it has one at both, and a backtick at either end
        // would join the fence: a space each side keeps the value as it is.
        string fence = new('`', longest + 1);
        bool pad = flat[0] == '`' || flat[^1] == '`' || (flat[0] == ' ' && flat[^1] == ' ');
        return pad ? $"{fence} {flat} {fence}" : $"{fence}{flat}{fence}";
    }

    /// <summary>
    /// Text that reads as itself in Markdown: on one line, with every character Markdown would act
    /// on escaped, so a value from a tenant can never become a link, emphasis, HTML or a new cell,
    /// nor, at the start of a line, a heading, a list or a quote. That includes what GitHub-style
    /// Markdown links by itself: the : of <c>https://</c>, the . after <c>www</c> and every @.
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
                || (at == digits && digits > 0 && each is '.' or ')')
                || (each == ':' && flat.AsSpan(at + 1).StartsWith("//", StringComparison.Ordinal))
                || (each == '.' && at >= 3 && flat.AsSpan(at - 3, 3).Equals("www", StringComparison.OrdinalIgnoreCase));
            _ = acts ? safe.Append('\\').Append(each) : safe.Append(each);
        }

        return safe.ToString();
    }

    // What Markdown acts on anywhere in a line; CommonMark lets any ASCII punctuation be escaped with
    // a backslash. An @ is GitHub's: it links an email address, or mailto: and xmpp: before one.
    private const string MarkdownActs = "\\`*_[]<>|~&@";

    // What it acts on only at the start of a line: a heading, a list, a quote, a rule.
    private const string LineStartActs = "#-+=";

    private static string Flat(string cell) => cell.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

    private static string CsvCell(string cell)
    {
        string safe = cell.Length > 0 && cell[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + cell : cell;
        return safe.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? "\"" + safe.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : safe;
    }
}
