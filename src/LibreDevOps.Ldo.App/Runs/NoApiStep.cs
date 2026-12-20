using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// Stands in for an HTTP request step whose API the settings file on this computer doesn't name:
/// it sends nothing and fails, saying which API and where to add it. The runbook still opens, and
/// the rest of it still runs.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="api">The id of the API it names.</param>
public sealed class NoApiStep(string id, Phrase name, Phrase purpose, IReadOnlyList<string> dependsOn, string api)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The id of the API it names.</summary>
    public string Api { get; } = api;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan => [new StepFact(CoreTexts.ApisApiLabel.With(), AppTexts.StepNoApiValue.Format(new TextValue("api", Api)))];

    /// <inheritdoc />
    /// <exception cref="ConfigException">Always: the settings file doesn't name the API.</exception>
    public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
        Task.FromException<StepOutcome>(new ConfigException(AppTexts.StepNoApi.With(new TextValue("api", Api)), AppTexts.StepNoApiHint.With()));
}
