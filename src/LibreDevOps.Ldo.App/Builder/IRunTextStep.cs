namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A step whose own text names values of its run in braces (<see cref="Core.Runbooks.RunText" />),
/// such as a Jira step's summary: the builder page tells it the runbook's name and what the runbook
/// asks for at Run, for its placeholders, its preview and the check of each name it uses.
/// </summary>
public interface IRunTextStep
{
    /// <summary>Tells it the runbook's name and the names of what it asks for at Run.</summary>
    /// <param name="runbook">The runbook's name, trimmed; empty while it has none.</param>
    /// <param name="inputs">The names of its inputs, in order.</param>
    void Ask(string runbook, IReadOnlyList<string> inputs);
}
