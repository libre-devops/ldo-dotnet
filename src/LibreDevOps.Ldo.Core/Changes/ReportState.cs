namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>How a run of changes ended.</summary>
public enum ReportState
{
    /// <summary>Everything asked for was made.</summary>
    Done,

    /// <summary>Nothing failed, but something waits, was stopped, could not be read, or was left alone with a problem.</summary>
    NeedsAttention,

    /// <summary>A change failed, and the rest were not attempted.</summary>
    Failed,
}
