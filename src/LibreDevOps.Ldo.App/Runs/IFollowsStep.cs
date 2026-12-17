using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// A page a runbook step's Open button leads to, such as Alerts for an alerts check, which can show
/// what the step read: set as the step was, with nothing typed to narrow it, and read again.
/// </summary>
public interface IFollowsStep
{
    /// <summary>
    /// Sets the page as the step was set (its window, its severity, whether only open ones), clears
    /// what was typed to narrow it, and reads again. A step of a kind the page does not know changes
    /// nothing. Where the page has no choice as narrow as the step's, it takes the next wider one,
    /// so it never shows less than the step read.
    /// </summary>
    /// <param name="origin">The step whose Open button was pressed.</param>
    void Follow(RunbookStep origin);
}
