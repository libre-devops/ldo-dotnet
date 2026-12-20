using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// A runbook step that reads Defender XDR's incident queue, changing nothing: the incidents raised
/// over a window, open ones only unless told otherwise, from a severity up. Like a hunt, a step
/// that is a check says what it expects, and finding otherwise needs a look.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="reader">Reads the incidents.</param>
/// <param name="clock">Tells the time the window ends at.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="window">How far back it looks.</param>
/// <param name="severity">The least severe read, or null for every severity.</param>
/// <param name="openOnly">Whether only open incidents are read.</param>
/// <param name="expect">What it expects to find.</param>
public sealed class IncidentsStep(
    string id,
    Phrase name,
    Phrase purpose,
    IncidentReader reader,
    TimeProvider clock,
    IReadOnlyList<string> dependsOn,
    HuntWindow window = HuntWindow.LastDay,
    string? severity = null,
    bool openOnly = true,
    HuntExpect expect = HuntExpect.Anything)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Id", "Severity", "Status", "Title", "Owner", "Sources", "Created"];

    /// <summary>How far back it looks.</summary>
    public HuntWindow Window { get; } = window;

    /// <summary>The least severe read, or null for every severity.</summary>
    public string? Severity { get; } = severity;

    /// <summary>Whether only open incidents are read.</summary>
    public bool OpenOnly { get; } = openOnly;

    /// <summary>What it expects to find.</summary>
    public HuntExpect Expect { get; } = expect;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.HuntingWindow.With(), HuntWindows.Span(window).ToString()),
        new StepFact(CloudTexts.IncidentStepStatus.With(), (openOnly ? CloudTexts.IncidentStepOpen : CloudTexts.IncidentStepAny).Format()),
        new StepFact(CloudTexts.IncidentStepSeverity.With(), severity is null ? CloudTexts.IncidentStepEverySeverity.Format() : CloudTexts.IncidentStepFrom.Format(new TextValue("severity", severity))),
        .. Expected(expect) is { } words ? [new StepFact(CloudTexts.HuntingExpect.With(), words)] : Array.Empty<StepFact>(),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        IncidentQuery query = new(clock.GetUtcNow() - HuntWindows.Length(Window), OpenOnly, Severity is null ? [] : IncidentSeverities.From(Severity));
        IReadOnlyList<Incident> incidents = await reader.ListAsync(query, cancellationToken).ConfigureAwait(false);
        bool met = HuntExpects.Met(Expect, incidents.Count);
        // Each row leads to the incident's own page in the Defender portal, where Graph gave one there.
        StepTable table = new(Columns, [.. incidents.Select(Row)]) { Links = [.. incidents.Select(reader.PageOf)], LinksTo = CloudTexts.IncidentStepPortal.With() };
        return new StepOutcome(met ? Summary(incidents.Count) : Unexpected(incidents.Count), [], table, NeedsAttention: !met);
    }

    private static string? Expected(HuntExpect expect) => expect switch
    {
        HuntExpect.NoRows => CloudTexts.IncidentStepExpectNone.Format(),
        HuntExpect.SomeRows => CloudTexts.IncidentStepExpectSome.Format(),
        HuntExpect.Anything or _ => null,
    };

    private static IReadOnlyList<string> Row(Incident incident) =>
    [
        incident.Id,
        IncidentSeverities.Name(incident.Severity),
        incident.Status,
        incident.Title,
        incident.AssignedTo,
        string.Join(", ", incident.SourceNames),
        incident.Created?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty,
    ];

    private static Phrase Summary(int count) => count switch
    {
        0 => CloudTexts.IncidentStepNone.With(),
        1 => CloudTexts.IncidentStepFoundOne.With(),
        _ => CloudTexts.IncidentStepFoundMany.With(new TextValue("count", count)),
    };

    // What was found when it is not what was expected: incidents where none should be, or none
    // where some should be.
    private static Phrase Unexpected(int count) => count switch
    {
        0 => CloudTexts.IncidentStepMissing.With(),
        1 => CloudTexts.IncidentStepUnexpectedOne.With(),
        _ => CloudTexts.IncidentStepUnexpectedMany.With(new TextValue("count", count)),
    };
}
