using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// A runbook step that lists the PIM requests waiting on the signed-in person to approve them,
/// in Azure, Entra and groups, newest first, with who asked and why, changing nothing: what to
/// decide is the Approvals page's. Anything waiting needs a look. An area it could not read is said
/// beside the rest and named in the summary, and makes the read incomplete: it never found none.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="reader">Reads PIM.</param>
/// <param name="dependsOn">The steps it waits for.</param>
public sealed class ApprovalsStep(string id, Phrase name, Phrase purpose, PimReader reader, IReadOnlyList<string> dependsOn)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    // In this order, as the PIM and Approvals pages group them.
    private static readonly PimArea[] Areas = [PimArea.Azure, PimArea.Entra, PimArea.Groups];
    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Area", "Role", "Scope", "Who", "Reason", "Ticket", "Asked", "For", "Id"];

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.ApprovalsStepReadsLabel.With(), CloudTexts.ApprovalsStepReads.Format()),
        new StepFact(CloudTexts.HuntingExpect.With(), CloudTexts.ApprovalsStepExpect.Format()),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        ApprovalsRead[] reads = await Task.WhenAll(Areas.Select(area => reader.ReadApprovalsAsync(area, cancellationToken))).ConfigureAwait(false);
        PimRequest[] waiting = [.. reads.SelectMany(read => read.Requests).OrderByDescending(request => request.Created ?? DateTimeOffset.MinValue)];
        StepFact[] failed =
        [
            .. reads.Where(read => read.Warning is not null).Select(read => new StepFact(
                CloudTexts.ApprovalsStepFailedLabel.With(),
                CloudTexts.ApprovalsStepFailed.Format(new TextValue("area", read.Area.ToString()), new TextValue("problem", Said(read.Warning!))))),
        ];
        return new StepOutcome(Summary(waiting.Length, reads), failed, new StepTable(Columns, [.. waiting.Select(Row)]), NeedsAttention: waiting.Length > 0, Incomplete: failed.Length > 0);
    }

    // How many are waiting. When an area could not be read, it says where they were looked for and
    // what could not be read, since a Jira record carries the summary and not the facts.
    private static Phrase Summary(int count, ApprovalsRead[] reads)
    {
        string[] read = [.. reads.Where(each => each.Warning is null).Select(each => AreaName(each.Area))];
        string[] unread = [.. reads.Where(each => each.Warning is not null).Select(each => AreaName(each.Area))];
        if (unread.Length == 0)
        {
            return count switch
            {
                0 => CloudTexts.ApprovalsStepNone.With(),
                1 => CloudTexts.ApprovalsStepFoundOne.With(),
                _ => CloudTexts.ApprovalsStepFoundMany.With(new TextValue("count", count)),
            };
        }

        TextValue missed = new("unread", Joined(unread));
        if (read.Length == 0)
        {
            return CloudTexts.ApprovalsStepUnread.With(missed);
        }

        TextValue looked = new("read", Joined(read));
        return count switch
        {
            0 => CloudTexts.ApprovalsStepPartNone.With(looked, missed),
            1 => CloudTexts.ApprovalsStepPartOne.With(looked, missed),
            _ => CloudTexts.ApprovalsStepPartMany.With(new TextValue("count", count), looked, missed),
        };
    }

    private static string AreaName(PimArea area) => area switch
    {
        PimArea.Azure => CloudTexts.ApprovalsStepAreaAzure.Format(),
        PimArea.Entra => CloudTexts.ApprovalsStepAreaEntra.Format(),
        PimArea.Groups or _ => CloudTexts.ApprovalsStepAreaGroups.Format(),
    };

    // One name alone, or the names with the last joined by "and".
    private static string Joined(string[] names) =>
        names.Length == 1 ? names[0] : CloudTexts.ApprovalsStepAreas.Format(new TextValue("first", string.Join(", ", names[..^1])), new TextValue("last", names[^1]));

    private static string Said(Problem problem) => problem.Hint is { } hint ? $"{problem.Text} {hint}" : problem.Text;

    private static IReadOnlyList<string> Row(PimRequest request) =>
    [
        request.Key.Area.ToString(),
        request.Role,
        request.Scope,
        request.PrincipalName.Length > 0 ? request.PrincipalName : request.PrincipalId,
        request.Reason,
        request.Ticket,
        request.Created?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty,
        request.Duration,
        request.Id,
    ];
}
