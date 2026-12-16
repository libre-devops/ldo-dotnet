using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>The rail, as the builder sees it: where a runbook saved is put, and one deleted taken off.</summary>
public interface IRunbookShelf
{
    /// <summary>Whether a runbook is running now, so it is not changed under its run.</summary>
    /// <param name="id">The runbook's id.</param>
    /// <returns>Whether it is running.</returns>
    bool IsRunning(string id);

    /// <summary>Puts a runbook on the rail, in place of the one with its id.</summary>
    /// <param name="runbook">The runbook.</param>
    void Put(RunbookSettings runbook);

    /// <summary>Takes a runbook off the rail.</summary>
    /// <param name="id">The runbook's id.</param>
    void Take(string id);
}
