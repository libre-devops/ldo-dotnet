using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// A runbook step that reads the person's roles in every PIM area and changes nothing. It fails
/// when an area cannot be read, naming it and saying why, so a missing permission or licence
/// shows before a step that activates a role needs it.
/// </summary>
/// <param name="id">A short fixed name, unique in its runbook.</param>
/// <param name="name">The step's name, as a person reads it.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="after">The steps that must succeed first.</param>
/// <param name="session">The profile's session.</param>
public sealed class PimReadStep(string id, Phrase name, Phrase purpose, IReadOnlyList<string> after, ProfileSession session)
    : RunbookStep(id, StepKind.Elevate, name, purpose, after)
{
    // Shown in this order, as the PIM page groups them.
    private static readonly PimArea[] Areas = [PimArea.Azure, PimArea.Entra, PimArea.Groups];

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } = [new StepFact(CloudTexts.StepPimReads.With(), CloudTexts.StepPimReadsAreas.Format())];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        AreaRead[] reads = await Task.WhenAll(Areas.Select(area => session.Pim.ReadAreaAsync(area, cancellationToken))).ConfigureAwait(false);
        AreaRead[] missing = [.. reads.Where(read => read.Warning is not null)];
        if (missing.Length > 0)
        {
            Problem first = missing[0].Warning!;
            string areas = string.Join(", ", missing.Select(read => read.Area.ToString()));
            throw new ApiException(CloudTexts.StepPimReadMissing.With(new TextValue("areas", areas), new TextValue("problem", Shown(first))))
            {
                Api = missing[0].Area.ToString(),
                Status = first.Status,
                ServiceCode = first.ServiceCode,
                RequestId = first.RequestId,
            };
        }

        List<StepFact> facts = [];
        foreach (AreaRead read in reads)
        {
            facts.Add(new StepFact(CoreTexts.Written.With(new TextValue("text", read.Area.ToString())), Counted(read.Roles).ToString()));
        }

        (int eligible, int active) = Counts(reads.SelectMany(read => read.Roles));
        return new StepOutcome(CloudTexts.StepPimReadAll.With(new TextValue("eligible", eligible), new TextValue("active", active)), facts);
    }

    private static Phrase Counted(IEnumerable<Standing> roles)
    {
        (int eligible, int active) = Counts(roles);
        return CloudTexts.StepPimAreaRead.With(new TextValue("eligible", eligible), new TextValue("active", active));
    }

    private static (int Eligible, int Active) Counts(IEnumerable<Standing> roles)
    {
        Standing[] all = [.. roles];
        return (all.Count(role => role.Eligible is not null), all.Count(role => role.Active is not null));
    }

    private static string Shown(Problem problem) => string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
}
