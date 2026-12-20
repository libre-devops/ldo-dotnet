using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The words of Defender for Cloud.</summary>
public static partial class CloudTexts
{
    /// <summary>What reading Defender for Cloud needs.</summary>
    public static readonly TextEntry DefenderForCloudHintScope = new("defender.for.cloud.hint.scope", "Reading Defender for Cloud requires Security Reader or Reader on the subscription.");

    /// <summary>The label of the subscriptions read.</summary>
    public static readonly TextEntry DefenderForCloudSubscriptions = new("defender.for.cloud.subscriptions", "Subscriptions");

    /// <summary>Every subscription the sign-in sees.</summary>
    public static readonly TextEntry DefenderForCloudEverySubscription = new("defender.for.cloud.subscriptions.every", "all subscriptions you can access in the tenant");

    /// <summary>The profile's own subscription.</summary>
    public static readonly TextEntry DefenderForCloudOneSubscription = new("defender.for.cloud.subscriptions.one", "profile subscription {id}");

    /// <summary>The label of the severities counted.</summary>
    public static readonly TextEntry DefenderForCloudCounts = new("defender.for.cloud.counts", "Severity");

    /// <summary>High alone.</summary>
    public static readonly TextEntry DefenderForCloudAtHigh = new("defender.for.cloud.at.high", "High");

    /// <summary>High and Medium.</summary>
    public static readonly TextEntry DefenderForCloudAtMedium = new("defender.for.cloud.at.medium", "Medium and above");

    /// <summary>Every severity.</summary>
    public static readonly TextEntry DefenderForCloudAtAny = new("defender.for.cloud.at.any", "all severities");

    /// <summary>The sign-in sees no subscription, so nothing was checked: said so that a record never reads as all clear.</summary>
    public static readonly TextEntry DefenderForCloudNoSubscriptions = new("defender.for.cloud.none", "No subscriptions found in this tenant for the signed-in account, so nothing was checked.");

    /// <summary>Nothing fails at the severity counted.</summary>
    public static readonly TextEntry DefenderForCloudClean = new("defender.for.cloud.clean", "No unhealthy recommendations ({severity}). Subscriptions: {count}.");

    /// <summary>Some fail at the severity counted.</summary>
    public static readonly TextEntry DefenderForCloudFailing = new("defender.for.cloud.failing", "Unhealthy recommendations ({severity}): {failing}. Subscriptions: {count}.");

    /// <summary>Some subscriptions could not be read.</summary>
    public static readonly TextEntry DefenderForCloudUnread = new("defender.for.cloud.unread", "Subscriptions not read: {unread} of {count} (see details). Unhealthy recommendations ({severity}) in the rest: {failing}.");

    /// <summary>The label of a subscription's secure score.</summary>
    public static readonly TextEntry DefenderForCloudScoreOf = new("defender.for.cloud.score.of", "Secure score");

    /// <summary>A subscription's secure score.</summary>
    public static readonly TextEntry DefenderForCloudScore = new("defender.for.cloud.score", "{subscription}: {current} of {max} ({percent}%)");

    /// <summary>A subscription with no secure score.</summary>
    public static readonly TextEntry DefenderForCloudNoScore = new("defender.for.cloud.score.none", "{subscription}: no secure score");

    /// <summary>The label of a subscription's plans.</summary>
    public static readonly TextEntry DefenderForCloudPlansOf = new("defender.for.cloud.plans.of", "Plans enabled");

    /// <summary>A subscription's plans on.</summary>
    public static readonly TextEntry DefenderForCloudPlansOn = new("defender.for.cloud.plans.on", "{subscription}: {on} of {count}, {names}");

    /// <summary>A subscription with no plan on.</summary>
    public static readonly TextEntry DefenderForCloudPlansNone = new("defender.for.cloud.plans.none", "{subscription}: 0 of {count}");

    /// <summary>The label of a subscription not read.</summary>
    public static readonly TextEntry DefenderForCloudNotRead = new("defender.for.cloud.not.read", "Read failed");

    /// <summary>A subscription not read, and why.</summary>
    public static readonly TextEntry DefenderForCloudNotReadWhy = new("defender.for.cloud.not.read.why", "{subscription}: {why}");

    /// <summary>The label of a subscription with more assessments than are read.</summary>
    public static readonly TextEntry DefenderForCloudCutOf = new("defender.for.cloud.cut.of", "Truncated");

    /// <summary>More assessments than are read.</summary>
    public static readonly TextEntry DefenderForCloudCut = new("defender.for.cloud.cut", "{subscription}: more than {most} assessments. Only the first {most} were read, so some unhealthy recommendations may be missing.");

    /// <summary>The label of the rows listed.</summary>
    public static readonly TextEntry DefenderForCloudListed = new("defender.for.cloud.listed", "Showing");

    /// <summary>Only the first rows listed.</summary>
    public static readonly TextEntry DefenderForCloudListedFirst = new("defender.for.cloud.listed.first", "first {most} of {count}, most severe first");
}
