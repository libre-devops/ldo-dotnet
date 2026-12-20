using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

/// <summary>
/// A runbook step that reads how each subscription stands in Defender for Cloud, as <c>ldo azure
/// secure-score</c>, <c>recommendations</c> and <c>defender-plans</c> do, changing nothing: the
/// profile's own subscription when it names one, else every one the sign-in sees. It lists the
/// recommendations failing at the severity asked or above, and says each subscription's secure
/// score and plans. Anything failing needs a look. A subscription that could not be read, or no
/// subscription to read at all, makes the read incomplete: it needs a look, and never found none.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="dependsOn">The steps it waits for.</param>
/// <param name="profile">The profile, for its tenant and its subscription.</param>
/// <param name="reader">Reads Defender for Cloud.</param>
/// <param name="severity">The least severe counted: high, medium or low.</param>
public sealed class DefenderForCloudStep(
    string id,
    Phrase name,
    Phrase purpose,
    IReadOnlyList<string> dependsOn,
    TenantProfile profile,
    DefenderForCloudReader reader,
    string severity = "high")
    : RunbookStep(id, StepKind.Posture, name, purpose, dependsOn)
{
    /// <summary>The most failing recommendations the table lists; the summary counts them all.</summary>
    public const int MostRows = 500;

    /// <summary>The severities a step may count from, most severe first.</summary>
    public static readonly IReadOnlyList<string> Severities = ["high", "medium", "low"];

    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Severity", "Recommendation", "Resource", "Subscription"];

    /// <summary>How far down the severities it counts: 0 for High alone, 2 for all three.</summary>
    public int Reach { get; } = Severities.ToList().FindIndex(each => string.Equals(each, severity, StringComparison.OrdinalIgnoreCase)) is >= 0 and var at
        ? at
        : throw new ArgumentException($"The severity {severity} is not high, medium or low.", nameof(severity));

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        new StepFact(
            CloudTexts.DefenderForCloudSubscriptions.With(),
            profile.SubscriptionId is { } pinned ? CloudTexts.DefenderForCloudOneSubscription.Format(new TextValue("id", pinned)) : CloudTexts.DefenderForCloudEverySubscription.Format()),
        new StepFact(CloudTexts.DefenderForCloudCounts.With(), Threshold().ToString()),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        IReadOnlyList<CloudSubscription> subscriptions = await reader.SubscriptionsAsync(profile, cancellationToken).ConfigureAwait(false);
        if (subscriptions.Count == 0)
        {
            return new StepOutcome(CloudTexts.DefenderForCloudNoSubscriptions.With(), [], null, Incomplete: true);
        }

        SubscriptionPosture[] postures = await Task.WhenAll(subscriptions.Select(subscription => reader.PostureAsync(subscription, cancellationToken))).ConfigureAwait(false);
        (CloudSubscription Subscription, Recommendation Recommendation)[] failing =
        [
            .. postures.SelectMany(posture => posture.Failing.Where(item => item.Rank <= Reach).Select(item => (posture.Subscription, item)))
                .OrderBy(pair => pair.item.Rank)
                .ThenBy(pair => pair.Subscription.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(pair => pair.item.Name, StringComparer.OrdinalIgnoreCase),
        ];
        int unread = postures.Count(posture => posture.Problem is not null);
        List<StepFact> facts = [.. postures.SelectMany(Facts)];
        if (failing.Length > MostRows)
        {
            facts.Add(new StepFact(CloudTexts.DefenderForCloudListed.With(), CloudTexts.DefenderForCloudListedFirst.Format(new TextValue("most", MostRows), new TextValue("count", failing.Length))));
        }

        StepTable table = new(Columns, [.. failing.Take(MostRows).Select(pair => Row(pair.Subscription, pair.Recommendation))]);
        return new StepOutcome(Summary(subscriptions.Count, failing.Length, unread), facts, table, NeedsAttention: failing.Length > 0, Incomplete: unread > 0);
    }

    private static IReadOnlyList<string> Row(CloudSubscription subscription, Recommendation recommendation) =>
        [recommendation.Severity, recommendation.Name, recommendation.ResourceName, subscription.Name.Length > 0 ? subscription.Name : subscription.Id];

    // What each subscription comes to: its score and its plans, or why it could not be read.
    private static IEnumerable<StepFact> Facts(SubscriptionPosture posture)
    {
        TextValue named = new("subscription", posture.Subscription.Name.Length > 0 ? posture.Subscription.Name : posture.Subscription.Id);
        if (posture.Problem is { } problem)
        {
            string why = problem.Hint is { } hint ? $"{problem.What} {hint}" : problem.What.ToString();
            yield return new StepFact(CloudTexts.DefenderForCloudNotRead.With(), CloudTexts.DefenderForCloudNotReadWhy.Format(named, new TextValue("why", why)));
            yield break;
        }

        yield return new StepFact(CloudTexts.DefenderForCloudScoreOf.With(), Score(posture.Score, named));
        int on = posture.Plans.Count(plan => plan.On);
        TextValue count = new("count", posture.Plans.Count);
        yield return new StepFact(
            CloudTexts.DefenderForCloudPlansOf.With(),
            on == 0
                ? CloudTexts.DefenderForCloudPlansNone.Format(named, count)
                : CloudTexts.DefenderForCloudPlansOn.Format(named, new TextValue("on", on), count, new TextValue("names", string.Join(", ", posture.Plans.Where(plan => plan.On).Select(plan => plan.Name)))));
        if (posture.FailingCut)
        {
            yield return new StepFact(CloudTexts.DefenderForCloudCutOf.With(), CloudTexts.DefenderForCloudCut.Format(named, new TextValue("most", DefenderForCloudReader.MostAssessments)));
        }
    }

    private static string Score(SecureScore? score, TextValue named) => score switch
    {
        { Current: { } current, Max: { } max, Percentage: { } share } => CloudTexts.DefenderForCloudScore.Format(
            named,
            new TextValue("current", current.ToString("0.##", CultureInfo.InvariantCulture)),
            new TextValue("max", max.ToString("0.##", CultureInfo.InvariantCulture)),
            new TextValue("percent", (share * 100).ToString("0", CultureInfo.InvariantCulture))),
        _ => CloudTexts.DefenderForCloudNoScore.Format(named),
    };

    private Phrase Threshold() => Reach switch
    {
        0 => CloudTexts.DefenderForCloudAtHigh.With(),
        1 => CloudTexts.DefenderForCloudAtMedium.With(),
        _ => CloudTexts.DefenderForCloudAtAny.With(),
    };

    private Phrase Summary(int count, int failing, int unread)
    {
        TextValue subscriptions = new("count", count);
        TextValue at = new("severity", Threshold().ToString());
        return (failing, unread) switch
        {
            (_, > 0) => CloudTexts.DefenderForCloudUnread.With(new TextValue("unread", unread), subscriptions, new TextValue("failing", failing), at),
            (0, _) => CloudTexts.DefenderForCloudClean.With(at, subscriptions),
            _ => CloudTexts.DefenderForCloudFailing.With(new TextValue("failing", failing), at, subscriptions),
        };
    }
}
