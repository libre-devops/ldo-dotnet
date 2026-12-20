using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// What a Jira step says it did, in its summary: what it did; with the check results, how many
/// checks ran (2 of 3 when not all did) and how many rows they found; and when a check it records
/// failed, was cancelled or was skipped, how many, which makes the step's outcome a warning.
/// </summary>
internal sealed class JiraSaid
{
    private readonly TextValue[] counts;
    private readonly bool results;

    /// <summary>Makes what a step says from what became of the checks it records.</summary>
    /// <param name="results">Whether the check results went in: without them nothing is counted.</param>
    /// <param name="checks">The checks it records, in order.</param>
    /// <param name="ended">What became of each, by its id.</param>
    /// <param name="findings">How many rows they found.</param>
    /// <param name="ran">How many of them ran.</param>
    internal JiraSaid(bool results, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepReport> ended, int findings, int ran)
    {
        ArgumentNullException.ThrowIfNull(checks);
        ArgumentNullException.ThrowIfNull(ended);
        this.results = results;
        TextValue counted = ran == checks.Count
            ? new("checks", ran)
            : new("checks", AtlassianTexts.StepChecksSome.Format(new TextValue("ran", ran), new TextValue("checks", checks.Count)));
        counts = [new("findings", findings), counted];
        Missing = checks.Count(check => ended.GetValueOrDefault(check.Id)?.State is StepState.Failed or StepState.Stopped or StepState.Skipped);
    }

    /// <summary>How many checks it records failed, were cancelled or were skipped: any makes its outcome a warning.</summary>
    internal int Missing { get; }

    /// <summary>The summary: the sentence with the counts, or the one without when the results didn't go in; then how many checks didn't succeed, when any didn't.</summary>
    /// <param name="counted">The sentence with the counts.</param>
    /// <param name="plain">The sentence without them.</param>
    /// <param name="named">What the sentence names: the issue, the project.</param>
    /// <returns>The summary.</returns>
    internal Phrase Of(TextEntry counted, TextEntry plain, params TextValue[] named)
    {
        ArgumentNullException.ThrowIfNull(counted);
        ArgumentNullException.ThrowIfNull(plain);
        Phrase said = (results ? counted : plain).With([.. named, .. counts]);
        return Missing switch
        {
            0 => said,
            1 => AtlassianTexts.StepNotSucceededOne.With(new TextValue("said", said.ToString())),
            _ => AtlassianTexts.StepNotSucceededMany.With(new TextValue("said", said.ToString()), new TextValue("count", Missing)),
        };
    }

    /// <summary>What became of each step a record waits for, by its id.</summary>
    /// <param name="waited">What became of each, in order.</param>
    /// <returns>The same, by id.</returns>
    internal static Dictionary<string, StepReport> Ended(IReadOnlyList<StepReport> waited)
    {
        ArgumentNullException.ThrowIfNull(waited);
        Dictionary<string, StepReport> ended = new(StringComparer.Ordinal);
        foreach (StepReport report in waited)
        {
            ended[report.StepId] = report;
        }

        return ended;
    }
}
