namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>Asks a person to answer a manual check: the runbook's page does, on the check's panel.</summary>
public interface IAsksPerson
{
    /// <summary>Shows the check's instructions, and its link when it has one, and waits for the person's answer.</summary>
    /// <param name="check">The check.</param>
    /// <param name="cancellationToken">Stops the wait, when the run is stopped.</param>
    /// <returns>Their answer.</returns>
    /// <exception cref="OperationCanceledException">The wait was stopped.</exception>
    Task<ManualAnswer> AskAsync(ManualStep check, CancellationToken cancellationToken);
}
