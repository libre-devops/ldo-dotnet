using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A step whose own text names values of its run in braces (<see cref="RunText" />), such as a Jira
/// step's summary: the builder page tells it the runbook's name and what the runbook asks for at
/// Run, for its placeholders, its preview and the check of each name it uses. A note goes only in
/// text of several lines, such as a comment, never in a summary.
/// </summary>
public interface IRunTextStep
{
    /// <summary>Tells it the runbook's name and what it asks for at Run.</summary>
    /// <param name="runbook">The runbook's name, trimmed; empty while it has none.</param>
    /// <param name="inputs">Its inputs, in order.</param>
    void Ask(string runbook, IReadOnlyList<RunInput> inputs);
}
