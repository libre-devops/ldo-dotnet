using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Detections;

/// <summary>
/// A runbook step that reads Defender XDR's custom detection rules, changing nothing, and lists
/// those that are off: turned off by Defender itself (auto-disabled), turned off by a person
/// (disabled), or either. It expects none, so any rule listed needs attention. Graph no longer says
/// why Defender turned a rule off, nor how its last run went: the status is the only sign left.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="reader">Reads the rules.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="status">Which rules it lists: auto-disabled, disabled, or any (either of the two).</param>
public sealed class DetectionsStep(
    string id,
    Phrase name,
    Phrase purpose,
    DetectionRuleReader reader,
    IReadOnlyList<string> dependsOn,
    string status = "auto-disabled")
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The most rules the table lists; the summary counts them all.</summary>
    public const int MostRows = 500;

    /// <summary>Which rules a step may list, as the settings file names them: auto-disabled, disabled, or any (either of the two).</summary>
    public static IReadOnlyList<string> Statuses { get; } = ["auto-disabled", "disabled", "any"];

    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Rule", "Status", "Severity", "Alert", "Modified", "Modified by", "Id"];

    /// <summary>Which rules it lists: auto-disabled, disabled or any.</summary>
    /// <exception cref="ArgumentException">It is none of those.</exception>
    public string Status { get; } = Statuses.Contains(status, StringComparer.Ordinal)
        ? status
        : throw new ArgumentException($"The status {status} is not auto-disabled, disabled or any.", nameof(status));

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        new StepFact(CloudTexts.IncidentStepStatus.With(), Which().Format()),
        new StepFact(CloudTexts.HuntingExpect.With(), CloudTexts.DetectionsStepExpect.Format()),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        IReadOnlyList<DetectionRule> rules = await reader.ListAsync(cancellationToken).ConfigureAwait(false);
        DetectionRule[] off = [.. rules.Where(Listed)];
        List<StepFact> facts = [];

        // Graph no longer says why: what auto-disabled means, and what to do, stands in for it.
        if (off.Any(rule => rule.AutoDisabled))
        {
            facts.Add(new StepFact(CloudTexts.DetectionsStepNoteLabel.With(), CloudTexts.DetectionsStepAutoNote.Format()));
        }

        if (off.Length > MostRows)
        {
            facts.Add(new StepFact(CloudTexts.DetectionsStepShowing.With(), CloudTexts.DetectionsStepFirst.Format(new TextValue("most", MostRows), new TextValue("count", off.Length))));
        }

        StepTable table = new(Columns, [.. off.Take(MostRows).Select(Row)]);
        TextValue which = new("status", Which().Format());
        Phrase summary = off.Length switch
        {
            0 => CloudTexts.DetectionsStepNone.With(which),
            1 => CloudTexts.DetectionsStepFoundOne.With(which),
            _ => CloudTexts.DetectionsStepFoundMany.With(new TextValue("count", off.Length), which),
        };
        return new StepOutcome(summary, facts, table, NeedsAttention: off.Length > 0);
    }

    // A rule in the state asked for; one whose state Graph did not give is in none.
    private bool Listed(DetectionRule rule) => Status switch
    {
        "auto-disabled" => rule.AutoDisabled,
        "disabled" => IsDisabled(rule),
        _ => rule.AutoDisabled || IsDisabled(rule),
    };

    private TextEntry Which() => Status switch
    {
        "auto-disabled" => CloudTexts.DetectionsStepAuto,
        "disabled" => CloudTexts.DetectionsStepDisabled,
        _ => CloudTexts.DetectionsStepEither,
    };

    private static bool IsDisabled(DetectionRule rule) => string.Equals(rule.Status, "disabled", StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<string> Row(DetectionRule rule) =>
    [
        rule.DisplayName,
        (rule.AutoDisabled ? CloudTexts.DetectionsStepAuto : CloudTexts.DetectionsStepDisabled).Format(),
        rule.Severity,
        rule.Title,
        Time(rule.Modified),
        rule.ModifiedBy,
        rule.Id,
    ];

    private static string Time(DateTimeOffset? when) =>
        when?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty;
}
