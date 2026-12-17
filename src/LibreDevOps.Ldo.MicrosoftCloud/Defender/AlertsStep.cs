using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// A runbook step that reads Defender for Endpoint's alerts, changing nothing: the alerts raised
/// over a window, those not resolved only unless told otherwise, from a severity up. Like a hunt,
/// a step that is a check says what it expects, and finding otherwise needs a look.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="reader">Reads the alerts.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="window">How far back it looks.</param>
/// <param name="severity">The least severe read (high, medium, low or informational), or null for every severity.</param>
/// <param name="openOnly">Whether only alerts not resolved are read.</param>
/// <param name="expect">What it expects to find.</param>
public sealed class AlertsStep(
    string id,
    Phrase name,
    Phrase purpose,
    AlertReader reader,
    IReadOnlyList<string> dependsOn,
    HuntWindow window = HuntWindow.LastDay,
    string? severity = null,
    bool openOnly = true,
    HuntExpect expect = HuntExpect.Anything)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Id", "Severity", "Status", "Title", "Device", "Category", "Incident", "Created"];

    /// <summary>How far back it looks.</summary>
    public HuntWindow Window { get; } = window;

    /// <summary>The least severe read, or null for every severity.</summary>
    public string? Severity { get; } = severity;

    /// <summary>Whether only alerts not resolved are read.</summary>
    public bool OpenOnly { get; } = openOnly;

    /// <summary>What it expects to find.</summary>
    public HuntExpect Expect { get; } = expect;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.HuntingWindow.With(), HuntWindows.Span(window).ToString()),
        new StepFact(CloudTexts.IncidentStepStatus.With(), (openOnly ? CloudTexts.AlertStepOpen : CloudTexts.AlertStepAny).Format()),
        new StepFact(CloudTexts.IncidentStepSeverity.With(), severity is null ? CloudTexts.IncidentStepEverySeverity.Format() : CloudTexts.IncidentStepFrom.Format(new TextValue("severity", severity))),
        .. Expected(expect) is { } words ? [new StepFact(CloudTexts.HuntingExpect.With(), words)] : Array.Empty<StepFact>(),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        AlertList read = await reader.ReadAsync(HuntWindows.Length(Window), cancellationToken).ConfigureAwait(false);
        int least = Severity is null ? int.MinValue : DefenderSeverity.Rank(Severity);
        List<MachineAlert> alerts = [.. read.Alerts.Where(alert => (!OpenOnly || !alert.IsResolved) && DefenderSeverity.Rank(alert.Severity) >= least)];
        bool met = HuntExpects.Met(Expect, alerts.Count);
        IReadOnlyList<StepFact> facts = read.Capped
            ? [new StepFact(CloudTexts.AlertStepCappedLabel.With(), CloudTexts.AlertStepCapped.Format(new TextValue("most", AlertReader.Most)))]
            : [];
        return new StepOutcome(met ? Summary(alerts.Count) : Unexpected(alerts.Count), facts, new StepTable(Columns, [.. alerts.Select(Row)]), NeedsAttention: !met);
    }

    private static string? Expected(HuntExpect expect) => expect switch
    {
        HuntExpect.NoRows => CloudTexts.AlertStepExpectNone.Format(),
        HuntExpect.SomeRows => CloudTexts.AlertStepExpectSome.Format(),
        HuntExpect.Anything or _ => null,
    };

    private static IReadOnlyList<string> Row(MachineAlert alert) =>
    [
        alert.Id,
        IncidentSeverities.Name(alert.Severity),
        alert.Status,
        alert.Title,
        alert.DeviceName,
        alert.Category,
        alert.IncidentId,
        alert.Created?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty,
    ];

    private static Phrase Summary(int count) => count switch
    {
        0 => CloudTexts.AlertStepNone.With(),
        1 => CloudTexts.AlertStepFoundOne.With(),
        _ => CloudTexts.AlertStepFoundMany.With(new TextValue("count", count)),
    };

    // What was found when it is not what was expected: alerts where none should be, or none where
    // some should be.
    private static Phrase Unexpected(int count) => count switch
    {
        0 => CloudTexts.AlertStepMissing.With(),
        1 => CloudTexts.AlertStepUnexpectedOne.With(),
        _ => CloudTexts.AlertStepUnexpectedMany.With(new TextValue("count", count)),
    };
}
