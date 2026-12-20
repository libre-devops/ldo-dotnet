using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>A table a step got back.</summary>
/// <param name="Columns">The column names, in order.</param>
/// <param name="Rows">The rows. Each has one value for each column, as text.</param>
public sealed record StepTable(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows)
{
    /// <summary>What a cell of a list column shows between its items.</summary>
    public const string ListSeparator = ", ";

    /// <summary>
    /// The columns whose cells each hold a list, such as an incident's devices, by the column's
    /// name: for each, every row's items, in the rows' order. A cell shows its items joined by
    /// <see cref="ListSeparator" />; a later step given the column takes each item as a value of
    /// its own (<see cref="Values" />), so an item with a comma in it stays whole. Empty when no
    /// column holds a list.
    /// </summary>
    /// <exception cref="ArgumentException">A name is not one of the table's columns, or a column does not have a list for each row.</exception>
    public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<string>>> Lists
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            foreach ((string column, IReadOnlyList<IReadOnlyList<string>> items) in value)
            {
                if (!Columns.Contains(column, StringComparer.Ordinal) || items is null || items.Count != Rows.Count || items.Any(row => row is null))
                {
                    throw new ArgumentException("A table's list is one of its columns, with a list for each row.", nameof(Lists));
                }
            }

            field = value.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        }
    } = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>(StringComparer.Ordinal);

    /// <summary>
    /// A column's values, row by row: each cell's text, or each of its items when the column holds
    /// a list. An empty cell or item, or a row too short for the column, gives none.
    /// </summary>
    /// <param name="column">The column's place.</param>
    /// <returns>The values, in order, each as it is.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The place is not one of the table's columns.</exception>
    public IEnumerable<string> Values(int column)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, Columns.Count);
        IEnumerable<string> values = Lists.TryGetValue(Columns[column], out IReadOnlyList<IReadOnlyList<string>>? lists)
            ? lists.SelectMany(items => items)
            : Rows.Select(row => column < row.Count ? row[column] : string.Empty);
        return values.Where(value => value.Length > 0);
    }

    /// <summary>
    /// The page each row leads to, in the rows' order, which the app offers to open in the browser,
    /// such as an incident's own page in the Defender portal. The step builds each from values it
    /// checked, or keeps one the service gave only once it has checked that it is on the service's
    /// own site; never a cell's text. Empty when no row leads anywhere, and null for a row that
    /// does not.
    /// </summary>
    /// <exception cref="ArgumentException">There is not one for each row, or one is not an absolute https address (<see cref="StepLinks"/>).</exception>
    public IReadOnlyList<Uri?> Links
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value.Count > 0 && value.Count != Rows.Count)
            {
                throw new ArgumentException("A table's links are one for each row, or none.", nameof(Links));
            }

            field = [.. value.Select(link => StepLinks.Checked(link, nameof(Links)))];
        }
    } = [];

    /// <summary>Where the rows' links lead, for the button that opens one, such as Defender; null when the step names no place.</summary>
    public Phrase? LinksTo { get; init; }
}
