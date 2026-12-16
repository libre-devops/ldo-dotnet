namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>What became of one change.</summary>
public enum ChangeResult
{
    /// <summary>It was made.</summary>
    Changed,

    /// <summary>It was taken, and now waits for someone to approve it.</summary>
    WaitingForApproval,

    /// <summary>It was taken, but the answer could not be read.</summary>
    AcceptedAnswerUnread,

    /// <summary>The service refused it, or gave no answer: the rest were not attempted.</summary>
    Failed,

    /// <summary>An earlier change failed, so this one was not tried.</summary>
    NotAttempted,

    /// <summary>The person stopped the run before this one.</summary>
    Stopped,
}
