using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Network;

/// <summary>
/// A runbook step that tries the way out to each Microsoft service the profile uses, without a
/// sign-in, as <c>ldo network test</c> does: through the proxy Windows is set to use, with the
/// certificates Windows trusts, as every other call goes. A service not reached needs a look, and
/// says what to try; the step itself never fails for it, so the rest of the run goes on.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="dependsOn">The steps it waits for.</param>
/// <param name="session">The profile's session, whose cloud says which services to try.</param>
public sealed class NetworkStep(string id, Phrase name, Phrase purpose, IReadOnlyList<string> dependsOn, ProfileSession session)
    : RunbookStep(id, StepKind.Network, name, purpose, dependsOn)
{
    private static readonly string[] Columns = ["Service", "Via", "Result", "Detail"];
    private readonly IReadOnlyList<ProbeTarget> targets = NetworkTargets.For(session.Profile.Cloud);

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        new StepFact(CloudTexts.NetworkCloud.With(), session.Profile.Cloud.Description),
        new StepFact(CloudTexts.NetworkServices.With(), string.Join(", ", targets.Select(target => target.Service.ToString()))),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        IReadOnlyList<ProbeResult> results = await session.Network.ProbeAllAsync(targets, cancellationToken).ConfigureAwait(false);
        int reached = results.Count(result => result.Reached);
        StepFact[] hints = [.. results.Where(result => result.Hint is not null).Select(result => new StepFact(result.Target.Service, result.Hint!.ToString()))];
        Phrase summary = reached == results.Count
            ? CloudTexts.NetworkAllReached.With(new TextValue("count", results.Count))
            : CloudTexts.NetworkSomeReached.With(new TextValue("reached", reached), new TextValue("count", results.Count));
        return new StepOutcome(summary, hints, new StepTable(Columns, [.. results.Select(Row)]), NeedsAttention: reached < results.Count);
    }

    private static string[] Row(ProbeResult result) =>
    [
        result.Target.Service.ToString(),
        result.Via,
        (result.Reached ? CloudTexts.NetworkReached : CloudTexts.NetworkNotReached).Format(),
        result.Reached && result.Target.Note is { } note && result.Status is >= 300 ? $"{result.Detail} ({note})" : result.Detail.ToString(),
    ];
}
