using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The words of Defender for Cloud.</summary>
public static partial class CloudTexts
{
    /// <summary>What reading Defender for Cloud needs.</summary>
    public static readonly TextEntry DefenderForCloudHintScope = new("defender.for.cloud.hint.scope", "Reading Defender for Cloud needs Security Reader, or Reader, on the subscription.");

    /// <summary>The label of the subscriptions read.</summary>
    public static readonly TextEntry DefenderForCloudSubscriptions = new("defender.for.cloud.subscriptions", "Reads");

    /// <summary>Every subscription the sign-in sees.</summary>
    public static readonly TextEntry DefenderForCloudEverySubscription = new("defender.for.cloud.subscriptions.every", "every subscription the sign-in sees in the tenant");

    /// <summary>The profile's own subscription.</summary>
    public static readonly TextEntry DefenderForCloudOneSubscription = new("defender.for.cloud.subscriptions.one", "the profile's subscription, {id}");

    /// <summary>The label of the severities counted.</summary>
    public static readonly TextEntry DefenderForCloudCounts = new("defender.for.cloud.counts", "Counts");

    /// <summary>High alone.</summary>
    public static readonly TextEntry DefenderForCloudAtHigh = new("defender.for.cloud.at.high", "High");

    /// <summary>High and Medium.</summary>
    public static readonly TextEntry DefenderForCloudAtMedium = new("defender.for.cloud.at.medium", "Medium or above");

    /// <summary>Every severity.</summary>
    public static readonly TextEntry DefenderForCloudAtAny = new("defender.for.cloud.at.any", "any severity");

    /// <summary>The sign-in sees no subscription.</summary>
    public static readonly TextEntry DefenderForCloudNoSubscriptions = new("defender.for.cloud.none", "The sign-in sees no subscriptions in this tenant, so there is nothing to read.");

    /// <summary>Nothing fails at the severity counted.</summary>
    public static readonly TextEntry DefenderForCloudClean = new("defender.for.cloud.clean", "Nothing failing at {severity}. Subscriptions read: {count}.");

    /// <summary>Some fail at the severity counted.</summary>
    public static readonly TextEntry DefenderForCloudFailing = new("defender.for.cloud.failing", "Failing at {severity}: {failing}. Subscriptions read: {count}.");

    /// <summary>Some subscriptions could not be read.</summary>
    public static readonly TextEntry DefenderForCloudUnread = new("defender.for.cloud.unread", "Subscriptions not read: {unread} of {count}, each says why. Failing at {severity} in the rest: {failing}.");

    /// <summary>The label of a subscription's secure score.</summary>
    public static readonly TextEntry DefenderForCloudScoreOf = new("defender.for.cloud.score.of", "Score");

    /// <summary>A subscription's secure score.</summary>
    public static readonly TextEntry DefenderForCloudScore = new("defender.for.cloud.score", "{subscription}: {current} of {max} ({percent}%)");

    /// <summary>A subscription with no secure score.</summary>
    public static readonly TextEntry DefenderForCloudNoScore = new("defender.for.cloud.score.none", "{subscription}: none, Defender for Cloud gives it no score");

    /// <summary>The label of a subscription's plans.</summary>
    public static readonly TextEntry DefenderForCloudPlansOf = new("defender.for.cloud.plans.of", "Plans on");

    /// <summary>A subscription's plans on.</summary>
    public static readonly TextEntry DefenderForCloudPlansOn = new("defender.for.cloud.plans.on", "{subscription}: {on} of {count}, {names}");

    /// <summary>A subscription with no plan on.</summary>
    public static readonly TextEntry DefenderForCloudPlansNone = new("defender.for.cloud.plans.none", "{subscription}: none of {count}");

    /// <summary>The label of a subscription not read.</summary>
    public static readonly TextEntry DefenderForCloudNotRead = new("defender.for.cloud.not.read", "Not read");

    /// <summary>A subscription not read, and why.</summary>
    public static readonly TextEntry DefenderForCloudNotReadWhy = new("defender.for.cloud.not.read.why", "{subscription}: {why}");

    /// <summary>The label of a subscription with more assessments than are read.</summary>
    public static readonly TextEntry DefenderForCloudCutOf = new("defender.for.cloud.cut.of", "Cut short");

    /// <summary>More assessments than are read.</summary>
    public static readonly TextEntry DefenderForCloudCut = new("defender.for.cloud.cut", "{subscription}: more than {most} assessments, only the first {most} read, so some failing may be missing");

    /// <summary>The label of the rows listed.</summary>
    public static readonly TextEntry DefenderForCloudListed = new("defender.for.cloud.listed", "Listed");

    /// <summary>Only the first rows listed.</summary>
    public static readonly TextEntry DefenderForCloudListedFirst = new("defender.for.cloud.listed.first", "the first {most} of {count}, the most severe first");
}
