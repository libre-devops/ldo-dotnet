using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>A hunt a team keeps: its id, name, what it is for and its query, and the runbook it is a step of, if any.</summary>
/// <param name="Id">The id it is kept under.</param>
/// <param name="Name">Its name.</param>
/// <param name="Purpose">What it looks for, or null.</param>
/// <param name="Query">The KQL, as the Hunting page runs it.</param>
/// <param name="Runbook">The name of the runbook it is a step of, or null for one of the team's own hunts.</param>
/// <param name="Window">How far back it looks.</param>
/// <param name="Workspace">The Log Analytics workspace a runbook's hunt runs in, by the name its runbook gives; null for Defender XDR.</param>
/// <param name="StepQuery">A runbook's hunt's own query, without the lines that declare what its runbook gives it; null when that is the query.</param>
public sealed record HuntEntry(string Id, string Name, string? Purpose, string Query, string? Runbook = null, HuntWindow Window = HuntWindow.LastMonth, string? Workspace = null, string? StepQuery = null)
{
    /// <summary>
    /// The query as a runbook's hunt step holds it: a runbook's hunt without the empty values the
    /// Hunting page declares for what its runbook gives it, as the runbook it goes into gives its own.
    /// </summary>
    public string ForStep => StepQuery ?? Query;
}

/// <summary>
/// The hunts to open on the Hunting page: the team's own, from the settings file's hunts table,
/// then those inside the team's runbooks. A hunts table that cannot be read is kept as a problem
/// for the page to show, and the runbooks' hunts are still offered.
/// </summary>
/// <param name="Entries">The hunts, the team's own first.</param>
/// <param name="Problem">What was wrong with the hunts table, or null.</param>
public sealed record HuntLibrary(IReadOnlyList<HuntEntry> Entries, Problem? Problem = null)
{
    /// <summary>No hunts.</summary>
    public static HuntLibrary Empty { get; } = new([]);

    /// <summary>The library from what the settings file holds.</summary>
    /// <param name="team">The team's own hunts.</param>
    /// <param name="runbooks">The team's runbooks, whose hunt steps are offered too.</param>
    /// <param name="problem">What was wrong with the hunts table, or null.</param>
    /// <returns>The library.</returns>
    public static HuntLibrary From(IReadOnlyList<HuntEntry> team, IEnumerable<RunbookSettings> runbooks, Problem? problem = null)
    {
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(runbooks);
        List<HuntEntry> entries = [.. team];
        foreach (RunbookSettings runbook in runbooks)
        {
            foreach (HuntStepSettings step in runbook.Steps.OfType<HuntStepSettings>())
            {
                // What its runbook asks for at Run is declared as empty text and each list it is given
                // as empty, so it runs on its own: edit them to look at something in particular.
                string query = string.Concat((runbook.Inputs ?? []).Select(input => HuntInput.LetText(input.Name, string.Empty)))
                    + string.Concat((step.Uses ?? []).Select(use => HuntInput.Let(use.Name, []))) + step.Query;
                entries.Add(new HuntEntry(step.Basics.Id, step.Basics.Name ?? step.Basics.Id, step.Basics.Purpose, query, runbook.Name, step.Window, step.Workspace?.Value, query == step.Query ? null : step.Query));
            }
        }

        return new HuntLibrary(entries, problem);
    }
}
