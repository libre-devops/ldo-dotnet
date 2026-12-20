using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// Stands in for a step that works in Jira when there is no Atlassian profile on this computer: it
/// checks for one, finds none, sends nothing, and passes needing a look. One team runbook then
/// serves a person without Jira too: the rest of it still runs.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="records">Whether the step it stands in for records its checks, and so runs once any of them succeeded, as that step would.</param>
public sealed class NoSiteStep(string id, Phrase name, Phrase purpose, IReadOnlyList<string> dependsOn, bool records = false)
    : RunbookStep(id, StepKind.Record, name, purpose, dependsOn)
{
    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } = [new StepFact(AppTexts.StepNoSiteLabel.With(), AppTexts.StepNoSiteValue.Format())];

    /// <inheritdoc />
    public override bool Records => records;

    /// <inheritdoc />
    public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
        Task.FromResult(new StepOutcome(AppTexts.StepNoSite.With(), [], NeedsAttention: true));
}
