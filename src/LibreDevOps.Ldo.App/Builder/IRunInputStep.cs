using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A step that takes what its runbook asks for at Run and columns of earlier steps, as a pivot
/// takes its indicators and a device check its devices: the builder page tells it the runbook's
/// inputs, of which it offers those of the kind it takes, and asks the names of its columns, which
/// no input may take.
/// </summary>
public interface IRunInputStep
{
    /// <summary>The names of the columns of earlier steps it is given.</summary>
    IEnumerable<string> UseNames { get; }

    /// <summary>Tells it what its runbook asks for at Run.</summary>
    /// <param name="inputs">The inputs, in order.</param>
    void Offer(IReadOnlyList<RunInput> inputs);
}
