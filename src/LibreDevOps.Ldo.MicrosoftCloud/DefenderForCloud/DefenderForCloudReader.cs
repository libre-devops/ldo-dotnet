using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

/// <summary>
/// Reads how subscriptions stand in Defender for Cloud through Resource Manager, as <c>ldo azure
/// secure-score</c>, <c>recommendations</c> and <c>defender-plans</c> do: each one's secure score and
/// the controls costing it most, the recommendations its resources fail, and its plans. It reads only.
/// </summary>
/// <param name="resourceManager">The profile's Resource Manager client.</param>
public sealed class DefenderForCloudReader(ApiClient resourceManager)
{
    /// <summary>The most assessments read for a subscription; past it, the failing ones listed may not be all.</summary>
    public const int MostAssessments = 20_000;

    private const string SubscriptionsApi = "2022-12-01";
    private const string SecureScoreApi = "2020-01-01";
    private const string AssessmentsApi = "2021-06-01";
    private const string PricingsApi = "2024-01-01";
    private const string NextLink = "nextLink";
    private const string Subscriptions = "/subscriptions";
    private const string Security = "/subscriptions/{subscription}/providers/Microsoft.Security";

    /// <summary>Gives the subscriptions to read: the profile's own when it names one, else every one the sign-in sees in its tenant, by name.</summary>
    /// <param name="profile">The profile.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The subscriptions.</returns>
    public async Task<IReadOnlyList<CloudSubscription>> SubscriptionsAsync(TenantProfile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.SubscriptionId is { } pinned)
        {
            string id = Guids.Require(pinned, "a subscription id");
            ApiResponse answer = await resourceManager.GetAsync(new ReadRequest(Subscriptions + "/{subscription}", $"{Subscriptions}/{id}", [new("api-version", SubscriptionsApi)]), cancellationToken).ConfigureAwait(false);
            return [CloudSubscription.Read(answer.Body)];
        }

        PagedItems read = await resourceManager.ListAsync(new ReadRequest(Subscriptions, Subscriptions, [new("api-version", SubscriptionsApi)]), NextLink, cancellationToken).ConfigureAwait(false);
        return
        [
            .. read.Items.Select(CloudSubscription.Read)
                .Where(subscription => subscription.TenantId.Length == 0 || string.Equals(subscription.TenantId, profile.TenantId, StringComparison.OrdinalIgnoreCase))
                .OrderBy(subscription => subscription.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(subscription => subscription.Id, StringComparer.Ordinal),
        ];
    }

    /// <summary>Reads how a subscription stands, its four reads at once; a failure is kept with it, so the rest can still be shown.</summary>
    /// <param name="subscription">The subscription.</param>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>How it stands, or why it could not be read.</returns>
    public async Task<SubscriptionPosture> PostureAsync(CloudSubscription subscription, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        try
        {
            string id = Guids.Require(subscription.Id, "a subscription id");
            Task<SecureScore?> score = ScoreAsync(id, cancellationToken);
            Task<IReadOnlyList<SecureScoreControl>> controls = ControlsAsync(id, cancellationToken);
            Task<(IReadOnlyList<Recommendation> Failing, bool Cut)> failing = FailingAsync(id, cancellationToken);
            Task<IReadOnlyList<DefenderPlan>> plans = PlansAsync(id, cancellationToken);
            await Task.WhenAll(score, controls, failing, plans).ConfigureAwait(false);
            (IReadOnlyList<Recommendation> found, bool cut) = await failing.ConfigureAwait(false);
            return new SubscriptionPosture(subscription, await score.ConfigureAwait(false), await controls.ConfigureAwait(false), found, cut, await plans.ConfigureAwait(false), null);
        }
        catch (LdoException error)
        {
            return new SubscriptionPosture(subscription, null, [], [], false, [], error);
        }
    }

    // The secure score, or null where Defender for Cloud has none for the subscription.
    private async Task<SecureScore?> ScoreAsync(string id, CancellationToken cancellationToken)
    {
        try
        {
            ApiResponse answer = await resourceManager.GetAsync(Read("/secureScores/ascScore", id, [new("api-version", SecureScoreApi)]), cancellationToken).ConfigureAwait(false);
            return SecureScore.Read(answer.Body);
        }
        catch (ApiException error) when (error.Status == 404)
        {
            return null;
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, CloudTexts.DefenderForCloudHintScope.With());
        }
    }

    // The controls worth points, those costing the most first.
    private async Task<IReadOnlyList<SecureScoreControl>> ControlsAsync(string id, CancellationToken cancellationToken)
    {
        IReadOnlyList<JsonElement> items = await ListAsync(Read("/secureScoreControls", id, [new("api-version", SecureScoreApi), new("$expand", "definition")]), int.MaxValue, cancellationToken).ConfigureAwait(false);
        return
        [
            .. items.Select(SecureScoreControl.Read)
                .Where(control => control.Max is > 0)
                .OrderByDescending(control => control.PointsLost)
                .ThenBy(control => control.Name, StringComparer.OrdinalIgnoreCase),
        ];
    }

    // What the resources fail, most severe first; the assessments are read up to a limit, and past it some may be missing.
    private async Task<(IReadOnlyList<Recommendation> Failing, bool Cut)> FailingAsync(string id, CancellationToken cancellationToken)
    {
        IReadOnlyList<JsonElement> items = await ListAsync(Read("/assessments", id, [new("api-version", AssessmentsApi), new("$expand", "metadata")]), MostAssessments + 1, cancellationToken).ConfigureAwait(false);
        Recommendation[] failing =
        [
            .. items.Take(MostAssessments).Select(Recommendation.Read)
                .Where(recommendation => recommendation.Unhealthy)
                .OrderBy(recommendation => recommendation.Rank)
                .ThenBy(recommendation => recommendation.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(recommendation => recommendation.ResourceId, StringComparer.OrdinalIgnoreCase),
        ];
        return (failing, items.Count > MostAssessments);
    }

    private async Task<IReadOnlyList<DefenderPlan>> PlansAsync(string id, CancellationToken cancellationToken)
    {
        IReadOnlyList<JsonElement> items = await ListAsync(Read("/pricings", id, [new("api-version", PricingsApi)]), int.MaxValue, cancellationToken).ConfigureAwait(false);
        return [.. items.Select(DefenderPlan.Read).OrderBy(plan => plan.Name, StringComparer.OrdinalIgnoreCase)];
    }

    private async Task<IReadOnlyList<JsonElement>> ListAsync(ReadRequest first, int most, CancellationToken cancellationToken)
    {
        try
        {
            return (await resourceManager.ListAsync(first, NextLink, most, cancellationToken).ConfigureAwait(false)).Items;
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, CloudTexts.DefenderForCloudHintScope.With());
        }
    }

    private static ReadRequest Read(string rest, string id, IReadOnlyList<KeyValuePair<string, string>> query) =>
        new(Security + rest, $"/subscriptions/{id}/providers/Microsoft.Security{rest}", query);
}
