namespace LibreDevOps.Ldo.Core.Http;

/// <summary>What to do after an attempt, and how long to wait first.</summary>
/// <param name="Step">What the loop does next.</param>
/// <param name="Wait">How long to wait before sending again. Zero unless the step is to wait.</param>
internal readonly record struct RetryDecision(NextStep Step, TimeSpan Wait)
{
    public static RetryDecision Done => new(NextStep.Done, TimeSpan.Zero);

    public static RetryDecision Fail => new(NextStep.Fail, TimeSpan.Zero);

    public static RetryDecision NewToken => new(NextStep.SendWithNewToken, TimeSpan.Zero);

    public static RetryDecision WaitFor(TimeSpan wait) => new(NextStep.WaitThenSend, wait);
}
