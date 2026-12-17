using System.Windows.Input;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>Something the command palette can do: go to a page, and run one of its commands there if it has one.</summary>
/// <param name="Name">What it is called, which the palette's search matches.</param>
/// <param name="Detail">Where it is: the page's name.</param>
/// <param name="Page">The page it goes to, or null to stay on the one on show.</param>
/// <param name="Action">What it runs there, or null only to go.</param>
public sealed record PaletteItem(string Name, string Detail, PageViewModel? Page, ICommand? Action)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;
}
