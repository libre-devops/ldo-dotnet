using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A runbook step that asks the Jira site who the kept token reads as, and changes nothing. It
/// fails when no token is kept or the site refuses it, so a record step later in the day does
/// not find out first.
/// </summary>
/// <param name="id">A short fixed name, unique in its runbook.</param>
/// <param name="name">The step's name, as a person reads it.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="after">The steps that must succeed first.</param>
/// <param name="session">The Atlassian profile's session.</param>
public sealed class JiraCheckStep(string id, Phrase name, Phrase purpose, IReadOnlyList<string> after, AtlassianSession session)
    : RunbookStep(id, StepKind.Record, name, purpose, after)
{
    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } = [new StepFact(AtlassianTexts.StepSite.With(), session.Profile.Site.Host)];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        AtlassianStatus status = await session.SignIn.CheckAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        TextValue site = new("site", session.Profile.Site.Host);
        return status switch
        {
            { State: AtlassianState.SignedIn, Who: { } who } => new StepOutcome(
                AtlassianTexts.StepChecked.With(site, new TextValue("person", who.DisplayName)),
                [new StepFact(AtlassianTexts.StepPerson.With(), who.DisplayName)]),
            { State: AtlassianState.NoToken } => throw new AuthException(AtlassianTexts.StepNoToken.With(site), AtlassianTexts.StepTokenHint.With()),
            _ => throw new AuthException(AtlassianTexts.StepNotChecked.With(site, new TextValue("problem", Shown(status))), AtlassianTexts.StepTokenHint.With()),
        };
    }

    private static string Shown(AtlassianStatus status) =>
        status.Problem is { } problem ? string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()) : status.State.ToString();
}
