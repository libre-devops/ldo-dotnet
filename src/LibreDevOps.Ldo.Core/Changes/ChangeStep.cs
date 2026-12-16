namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>Where one change has got to.</summary>
public enum ChangeStep
{
    /// <summary>It is being sent.</summary>
    Sending,

    /// <summary>It is finished, one way or another.</summary>
    Finished,
}
