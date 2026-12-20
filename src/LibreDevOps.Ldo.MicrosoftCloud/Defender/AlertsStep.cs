using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// A runbook step that reads Defender for Endpoint's alerts, or those of every service Defender XDR
/// gathers them from, changing nothing: the alerts raised over a window, those not resolved only
/// unless told otherwise, from a severity up, chosen before the newest <see cref="AlertReader.Most"/>
/// are kept. Like a hunt, a step that is a check says what it expects, and finding otherwise needs a
/// look; a read that may have left some out says so in its summary, and never counts as finding none.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="reader">Reads Defender for Endpoint's alerts.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="window">How far back it looks.</param>
/// <param name="severity">The least severe read (high, medium, low or informational), or null for every severity.</param>
/// <param name="openOnly">Whether only alerts not resolved are read.</param>
/// <param name="expect">What it expects to find.</param>
/// <param name="everyService">Reads every service's alerts through Graph in place of <paramref name="reader" />, and its table names each alert's service; Defender for Endpoint's alone when null.</param>
public sealed class AlertsStep(
    string id,
    Phrase name,
    Phrase purpose,
    AlertReader reader,
    IReadOnlyList<string> dependsOn,
    HuntWindow window = HuntWindow.LastDay,
    string? severity = null,
    bool openOnly = true,
    HuntExpect expect = HuntExpect.Anything,
    SecurityAlertReader? everyService = null)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Id", "Severity", "Status", "Title", "Device", "Category", "Incident", "Created"];

    /// <summary>The columns of its table when it reads every service's alerts: the same, with the service each came from before its title, which is long.</summary>
    public static IReadOnlyList<string> AllColumns { get; } = ["Id", "Severity", "Status", "Source", "Title", "Device", "Category", "Incident", "Created"];

    /// <summary>Which services it reads alerts from.</summary>
    public AlertSource Source { get; } = everyService is null ? AlertSource.Endpoint : AlertSource.All;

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
        .. everyService is null ? Array.Empty<StepFact>() : [new StepFact(CloudTexts.AlertStepSource.With(), CloudTexts.AlertStepSourceAll.Format())],
        new StepFact(CloudTexts.HuntingWindow.With(), HuntWindows.Span(window).ToString()),
        new StepFact(CloudTexts.IncidentStepStatus.With(), (openOnly ? CloudTexts.AlertStepOpen : CloudTexts.AlertStepAny).Format()),
        new StepFact(CloudTexts.IncidentStepSeverity.With(), severity is null ? CloudTexts.IncidentStepEverySeverity.Format() : CloudTexts.IncidentStepFrom.Format(new TextValue("severity", severity))),
        .. Expected(expect) is { } words ? [new StepFact(CloudTexts.HuntingExpect.With(), words)] : Array.Empty<StepFact>(),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        // Graph is given the step's own filter, as the incident queue's reader is: every service's
        // alerts are wanted or not before the newest are kept.
        if (everyService is not null)
        {
            SecurityAlertList all = await everyService.ReadAsync(HuntWindows.Length(Window), Severity, OpenOnly, cancellationToken).ConfigureAwait(false);
            StepTable table = new(AllColumns, [.. all.Alerts.Select(Row)])
            {
                Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>(StringComparer.Ordinal) { ["Device"] = [.. all.Alerts.Select(alert => alert.Alert.Devices)] },
            };
            return Outcome(all.Alerts.Count, all.Capped, table);
        }

        // The step's own filter is given to the read, so it is applied before the newest are kept.
        int least = Severity is null ? int.MinValue : DefenderSeverity.Rank(Severity);
        AlertList read = await reader.ReadAsync(HuntWindows.Length(Window), alert => (!OpenOnly || !alert.IsResolved) && DefenderSeverity.Rank(alert.Severity) >= least, cancellationToken).ConfigureAwait(false);
        return Outcome(read.Alerts.Count, read.Capped, new StepTable(Columns, [.. read.Alerts.Select(Row)]));
    }

    // What was found, said as what was expected or not; a read that may have left some out cannot
    // show that there are none.
    private StepOutcome Outcome(int count, bool capped, StepTable table)
    {
        bool met = HuntExpects.Met(Expect, count) && !(capped && Expect == HuntExpect.NoRows);
        IReadOnlyList<StepFact> facts = capped
            ? [new StepFact(CloudTexts.AlertStepCappedLabel.With(), CloudTexts.AlertStepCapped.Format(new TextValue("most", AlertReader.Most)))]
            : [];
        Phrase said = (capped, met) switch
        {
            (true, _) => Capped(count, met),
            (false, true) => Summary(count),
            (false, false) => Unexpected(count),
        };
        return new StepOutcome(said, facts, table, NeedsAttention: !met, Incomplete: capped);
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

    // Graph's status as it gives it, and the service by the name the portal gives it.
    private static IReadOnlyList<string> Row(SecurityAlert alert) =>
    [
        alert.Alert.Id,
        IncidentSeverities.Name(alert.Alert.Severity),
        alert.Alert.Status,
        alert.Alert.SourceName,
        alert.Alert.Title,
        string.Join(StepTable.ListSeparator, alert.Alert.Devices),
        alert.Category,
        alert.IncidentId,
        alert.Alert.Created?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty,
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

    // What was found when the read may have left some out: how many at least, or none in what was
    // read. The summary says so itself, since a Jira record carries the summary and not the note.
    private static Phrase Capped(int count, bool met) => (count, met) switch
    {
        (0, _) => CloudTexts.AlertStepCappedNone.With(new TextValue("most", AlertReader.Most)),
        (_, true) => CloudTexts.AlertStepCappedFound.With(new TextValue("count", count)),
        _ => CloudTexts.AlertStepCappedUnexpected.With(new TextValue("count", count)),
    };
}
