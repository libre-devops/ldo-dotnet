using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>A table a step got back.</summary>
/// <param name="Columns">The column names, in order.</param>
/// <param name="Rows">The rows. Each has one value for each column, as text.</param>
public sealed record StepTable(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows)
{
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
