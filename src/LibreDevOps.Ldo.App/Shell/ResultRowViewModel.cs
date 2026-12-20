using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A row of results as drawn: a cell for each column, the page it leads to, and whether it is the one chosen.</summary>
public sealed partial class ResultRowViewModel : ObservableObject
{
    /// <summary>Makes the row.</summary>
    /// <param name="cells">A cell for each column, in order.</param>
    /// <param name="link">The page it leads to, as the step built it, or null.</param>
    public ResultRowViewModel(IReadOnlyList<ResultCell> cells, Uri? link)
    {
        ArgumentNullException.ThrowIfNull(cells);
        Cells = cells;
        Link = link;
    }

    /// <summary>What a screen reader says for it as a line of a list: each column's name and value.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => string.Join(", ", Cells.Select(cell => cell.Spoken));

    /// <summary>A cell for each column, in order.</summary>
    public IReadOnlyList<ResultCell> Cells { get; }

    /// <summary>The page it leads to, as the step built it, or null.</summary>
    public Uri? Link { get; }

    /// <summary>Whether it is the row chosen, which the button beside the table opens.</summary>
    [ObservableProperty]
    public partial bool IsChosen { get; internal set; }
}
