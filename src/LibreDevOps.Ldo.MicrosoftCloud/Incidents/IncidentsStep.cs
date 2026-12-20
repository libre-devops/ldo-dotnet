using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// A runbook step that reads Defender XDR's incident queue, changing nothing: the incidents created
/// (or last updated) over a window, or open ones at any time; open ones only unless told otherwise;
/// from a severity up; anyone's, those with no owner, or the signed-in user's; from any service or
/// some. Like a hunt, a step that is a check says what it expects, and finding otherwise needs a look.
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
/// <param name="owner">Whose incidents are read.</param>
/// <param name="anyTime">Whether open incidents are read whenever they were created, the window aside.</param>
/// <param name="byUpdated">Whether the window is on when each incident was last updated, rather than created.</param>
/// <param name="sources">The services read from, by Graph's serviceSource values, or null for every one.</param>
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
    HuntExpect expect = HuntExpect.Anything,
    IncidentOwner owner = IncidentOwner.Anyone,
    bool anyTime = false,
    bool byUpdated = false,
    IReadOnlyList<string>? sources = null)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>
    /// The columns of its table, in order: what a hunt after it may be given. Devices and Users hold
    /// lists, and a hunt given one takes each device or user as a value of its own.
    /// </summary>
    public static IReadOnlyList<string> Columns { get; } = ["Id", "Severity", "Status", "Title", "Owner", "Sources", "Devices", "Users", "Created", "Updated"];

    /// <summary>How far back it looks, unless it reads at <see cref="AnyTime" />.</summary>
    public HuntWindow Window { get; } = window;

    /// <summary>The least severe read, or null for every severity.</summary>
    public string? Severity { get; } = severity;

    /// <summary>Whether only open incidents are read.</summary>
    public bool OpenOnly { get; } = openOnly;

    /// <summary>What it expects to find.</summary>
    public HuntExpect Expect { get; } = expect;

    /// <summary>Whose incidents are read.</summary>
    public IncidentOwner Owner { get; } = owner;

    /// <summary>Whether open incidents are read whenever they were created, the window aside. Only open ones may be.</summary>
    /// <exception cref="ArgumentException">It reads at any time incidents of every status.</exception>
    public bool AnyTime { get; } = anyTime && !openOnly
        ? throw new ArgumentException("Only open incidents are read at any time.", nameof(anyTime))
        : anyTime;

    /// <summary>Whether the window is on when each incident was last updated, rather than created.</summary>
    public bool ByUpdated { get; } = byUpdated;

    /// <summary>The services read from, by Graph's serviceSource values, or empty for every one.</summary>
    public IReadOnlyList<string> Sources { get; } = sources ?? [];

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.HuntingWindow.With(), Span(window, anyTime, byUpdated)),
        new StepFact(CloudTexts.IncidentStepStatus.With(), (openOnly ? CloudTexts.IncidentStepOpen : CloudTexts.IncidentStepAny).Format()),
        new StepFact(CloudTexts.IncidentStepSeverity.With(), severity is null ? CloudTexts.IncidentStepEverySeverity.Format() : CloudTexts.IncidentStepFrom.Format(new TextValue("severity", severity))),
        .. Whose(owner) is { } whose ? [new StepFact(CloudTexts.IncidentStepOwner.With(), whose)] : Array.Empty<StepFact>(),
        .. sources is { Count: > 0 } ? [new StepFact(CloudTexts.IncidentStepSources.With(), string.Join(", ", sources.Select(IncidentSources.Name)))] : Array.Empty<StepFact>(),
        .. Expected(expect) is { } words ? [new StepFact(CloudTexts.HuntingExpect.With(), words)] : Array.Empty<StepFact>(),
    ];

    /// <inheritdoc />
    /// <exception cref="ConfigException">It reads the signed-in user's incidents, and the profile signs in as an app.</exception>
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        List<StepFact> facts = [];
        string? assignedTo = Owner switch
        {
            IncidentOwner.Unassigned => string.Empty,
            IncidentOwner.Me => await MeAsync(facts, cancellationToken).ConfigureAwait(false),
            IncidentOwner.Anyone or _ => null,
        };
        IncidentQuery query = new(AnyTime ? null : clock.GetUtcNow() - HuntWindows.Length(Window), OpenOnly, Severity is null ? [] : IncidentSeverities.From(Severity), ByUpdated)
        {
            AssignedTo = assignedTo,
            Sources = Sources,
        };
        IReadOnlyList<Incident> incidents = await reader.ListAsync(query, cancellationToken).ConfigureAwait(false);
        bool met = HuntExpects.Met(Expect, incidents.Count);

        // Each row leads to the incident's own page in the Defender portal, where Graph gave one
        // there. Its devices and users are lists, so a hunt after it is given each one apart.
        StepTable table = new(Columns, [.. incidents.Select(Row)])
        {
            Links = [.. incidents.Select(reader.PageOf)],
            LinksTo = CloudTexts.IncidentStepPortal.With(),
            Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>(StringComparer.Ordinal)
            {
                ["Devices"] = [.. incidents.Select(incident => incident.Devices)],
                ["Users"] = [.. incidents.Select(incident => incident.Users)],
            },
        };
        return new StepOutcome(met ? Summary(incidents.Count) : Unexpected(incidents.Count), facts, table, NeedsAttention: !met);
    }

    // The signed-in user, whose incidents are read, said with the results. A profile that signs in
    // as an app has no user, and the step can't tell whose to read.
    private async Task<string> MeAsync(List<StepFact> facts, CancellationToken cancellationToken)
    {
        string me = await reader.SignedInUserAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new ConfigException(CloudTexts.IncidentStepNoMe.With(), CloudTexts.IncidentStepNoMeHint.With());
        facts.Add(new StepFact(CloudTexts.IncidentStepOwner.With(), me));
        return me;
    }

    private static string Span(HuntWindow window, bool anyTime, bool byUpdated)
    {
        if (anyTime)
        {
            return CloudTexts.IncidentStepAnyTime.Format();
        }

        string span = HuntWindows.Span(window).ToString();
        return byUpdated ? CloudTexts.IncidentStepUpdatedIn.Format(new TextValue("span", span)) : span;
    }

    private static string? Whose(IncidentOwner owner) => owner switch
    {
        IncidentOwner.Unassigned => CloudTexts.IncidentStepUnassigned.Format(),
        IncidentOwner.Me => CloudTexts.IncidentStepMe.Format(),
        IncidentOwner.Anyone or _ => null,
    };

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
        string.Join(StepTable.ListSeparator, incident.Devices),
        string.Join(StepTable.ListSeparator, incident.Users),
        Time(incident.Created),
        Time(incident.Updated),
    ];

    private static string Time(DateTimeOffset? when) =>
        when?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty;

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
