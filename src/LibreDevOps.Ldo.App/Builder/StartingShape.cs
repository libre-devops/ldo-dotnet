using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A runbook a new one can start from: the shape of a common piece of work, as steps with nothing
/// of a tenant's chosen. Roles, workspaces, projects and issues are left to pick, and a hunt is the
/// library's where the library has it, or is left to write.
/// </summary>
public sealed class StartingShape
{
    private readonly Func<HuntLibrary, RunbookSettings> make;

    /// <summary>Makes it.</summary>
    /// <param name="name">Its name, which the runbook takes unless one is typed.</param>
    /// <param name="purpose">What it does.</param>
    /// <param name="make">The runbook, its hunts filled from a library where it has them.</param>
    internal StartingShape(TextEntry name, TextEntry purpose, Func<HuntLibrary, RunbookSettings> make)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(purpose);
        Name = name.Format();
        Purpose = purpose.Format();
        this.make = make ?? throw new ArgumentNullException(nameof(make));
    }

    /// <summary>Its name, which the runbook takes unless one is typed.</summary>
    public string Name { get; }

    /// <summary>What it does.</summary>
    public string Purpose { get; }

    /// <summary>What a screen reader says for its button: Start from, then its name.</summary>
    public string StartName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderStartsLabel.Format()), new TextValue("item", Name));

    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its name.</returns>
    public override string ToString() => Name;

    /// <summary>The runbook, as settings: its hunts are the library's where it has them.</summary>
    /// <param name="library">The team's hunts.</param>
    /// <returns>The runbook, not saved anywhere.</returns>
    public RunbookSettings For(HuntLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        return make(library);
    }
}
