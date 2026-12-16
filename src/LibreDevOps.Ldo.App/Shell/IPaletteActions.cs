namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A page with commands of its own for the command palette.</summary>
public interface IPaletteActions
{
    /// <summary>The page's commands, each going to the page.</summary>
    IEnumerable<PaletteItem> PaletteActions { get; }
}
