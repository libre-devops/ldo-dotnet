namespace LibreDevOps.Ldo.Core.Http;

/// <summary>What the loop does after an attempt.</summary>
internal enum NextStep
{
    /// <summary>The answer is good: read it.</summary>
    Done,

    /// <summary>Give up and raise the error.</summary>
    Fail,

    /// <summary>Wait, then send again.</summary>
    WaitThenSend,

    /// <summary>Drop the token that was refused and send once more with a new one. No wait, and it does not count as a send.</summary>
    SendWithNewToken,
}
