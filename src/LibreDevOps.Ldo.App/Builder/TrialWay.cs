namespace LibreDevOps.Ldo.App.Builder;

/// <summary>How a step of a runbook being built can be tried on its own, from its card.</summary>
public enum TrialWay
{
    /// <summary>It can't be: a manual check waits for a person, and a sign-in is the first step of every try.</summary>
    None,

    /// <summary>Run step: it only reads, so it runs as a run would run it.</summary>
    Run,

    /// <summary>Preview step: it changes something, so it says what it would send and sends nothing.</summary>
    Preview,
}
