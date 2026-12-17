using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

/// <summary>How one subscription stands in Defender for Cloud, or why it could not be read.</summary>
/// <param name="Subscription">The subscription.</param>
/// <param name="Score">Its secure score, or null where Defender for Cloud gives none.</param>
/// <param name="Controls">Its controls, those costing the most points first.</param>
/// <param name="Failing">The recommendations its resources fail, most severe first.</param>
/// <param name="FailingCut">Whether there were more assessments than are read, so some failing may not be listed.</param>
/// <param name="Plans">Its plans, by name.</param>
/// <param name="Problem">Why it could not be read, or null when it was.</param>
public sealed record SubscriptionPosture(
    CloudSubscription Subscription,
    SecureScore? Score,
    IReadOnlyList<SecureScoreControl> Controls,
    IReadOnlyList<Recommendation> Failing,
    bool FailingCut,
    IReadOnlyList<DefenderPlan> Plans,
    LdoException? Problem);
