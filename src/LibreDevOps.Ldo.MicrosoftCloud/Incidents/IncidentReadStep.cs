using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// A runbook step that reads one incident in Defender XDR, changing nothing: the one whose id the
/// runbook's Incident input is given at Run, with its alerts. Each alert is a row, leading to its
/// page in the Defender portal where Graph gives one, with the devices and users its evidence names
/// as lists, so a hunt after it is given each one apart, as after the incidents check. The incident
/// itself is said in its facts. An incident not resolved needs attention: it is still being worked
/// on, or it was merged into another. An input that may be left empty, left empty, reads nothing,
/// and the step is skipped.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="reader">Reads the incident.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="input">The name of the runbook's Incident input that gives the incident's id.</param>
/// <param name="inputs">What its runbook asks for at Run, and what this run was given.</param>
public sealed class IncidentReadStep(
    string id,
    Phrase name,
    Phrase purpose,
    IncidentReader reader,
    IReadOnlyList<string> dependsOn,
    string input,
    RunInputs inputs)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The most alerts the table lists; the summary counts them all.</summary>
    public const int MostRows = 500;

    private const string Resolved = "resolved";

    /// <summary>
    /// The columns of its table, in order: what a hunt after it may be given. Devices and Users hold
    /// lists, and a hunt given one takes each device or user as a value of its own.
    /// </summary>
    public static IReadOnlyList<string> Columns { get; } = ["Alert", "Title", "Severity", "Status", "Source", "Devices", "Users", "Created"];

    /// <summary>What its runbook asks for at Run, and what this run was given.</summary>
    public RunInputs Inputs { get; } = inputs ?? throw new ArgumentNullException(nameof(inputs));

    /// <summary>The runbook's Incident input that gives the incident's id.</summary>
    /// <exception cref="ArgumentException">The runbook asks for no Incident input of that name.</exception>
    public RunInput Input { get; } = inputs?.Asked.FirstOrDefault(asked => string.Equals(asked.Name, input, StringComparison.Ordinal) && asked.Kind == RunInputKind.Incident)
        ?? throw new ArgumentException($"The runbook asks for no Incident input named {input}.", nameof(input));

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan => [new StepFact(CloudTexts.IncidentReadLabel.With(), RunText.Placeholder(Input.Name), IsCode: true)];

    /// <inheritdoc />
    /// <exception cref="InputException">The id given is not an incident's.</exception>
    /// <exception cref="NotFoundException">No incident has the id given.</exception>
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        // Only an input that may be left empty is: there is then no incident to read.
        string given = Inputs.Values.GetValueOrDefault(Input.Name) ?? string.Empty;
        if (given.Length == 0)
        {
            return new StepOutcome(CloudTexts.IncidentReadNoId.With(), []) { NotNeeded = true };
        }

        // Checked again as its kind checks it; the reader makes it an incident's id again before it
        // goes into the request's path.
        string asked = Input.Check(given) ?? throw new InputException(CloudTexts.IncidentIdBad.With(new TextValue("id", given)));
        Incident incident;
        try
        {
            incident = await reader.ReadAsync(asked, cancellationToken).ConfigureAwait(false);
        }
        catch (NotFoundException missing)
        {
            throw new NotFoundException(missing.What, CloudTexts.IncidentReadNotFoundHint.With());
        }

        string shownId = incident.Id.Length > 0 ? incident.Id : asked;
        IncidentAlert[] alerts =
        [
            .. incident.Alerts.OrderBy(alert => IncidentSeverities.Rank(alert.Severity)).ThenByDescending(alert => alert.Created ?? DateTimeOffset.MinValue),
        ];
        IncidentAlert[] listed = [.. alerts.Take(MostRows)];
        List<StepFact> facts = Facts(incident, shownId);
        if (alerts.Length > MostRows)
        {
            facts.Add(new StepFact(CloudTexts.IncidentReadShowing.With(), CloudTexts.IncidentReadFirst.Format(new TextValue("most", MostRows), new TextValue("count", alerts.Length))));
        }

        // Each row leads to the alert's own page in the Defender portal, where Graph gave one there.
        // Its devices and users are lists, so a hunt after it is given each one apart.
        StepTable table = new(Columns, [.. listed.Select(Row)])
        {
            Links = [.. listed.Select(reader.PageOf)],
            LinksTo = CloudTexts.IncidentStepPortal.With(),
            Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>(StringComparer.Ordinal)
            {
                ["Devices"] = [.. listed.Select(alert => alert.Devices)],
                ["Users"] = [.. listed.Select(alert => alert.Users)],
            },
        };
        bool resolved = string.Equals(incident.Status, Resolved, StringComparison.Ordinal);
        return new StepOutcome(Summary(incident, shownId, alerts.Length), facts, table, NeedsAttention: !resolved);
    }

    // The incident itself, as the Incidents page shows it: who has it, and what it was found to be.
    private List<StepFact> Facts(Incident incident, string shownId)
    {
        List<StepFact> facts =
        [
            new StepFact(CloudTexts.IncidentReadTitle.With(), incident.Title),
            new StepFact(CloudTexts.IncidentStepSeverity.With(), IncidentSeverities.Name(incident.Severity)),
            new StepFact(CloudTexts.IncidentStepStatus.With(), StatusOf(incident)),
            new StepFact(CloudTexts.IncidentStepOwner.With(), incident.AssignedTo.Length > 0 ? incident.AssignedTo : CloudTexts.IncidentStepUnassigned.Format()),
            new StepFact(CloudTexts.IncidentReadClassification.With(), Given(incident.Classification)),
            new StepFact(CloudTexts.IncidentReadDetermination.With(), Given(incident.Determination)),
        ];
        if (incident.RedirectedTo.Length > 0)
        {
            facts.Add(new StepFact(CloudTexts.IncidentReadMergedInto.With(), incident.RedirectedTo));
        }

        if (reader.PageOf(incident) is { } page)
        {
            facts.Add(new StepFact(CloudTexts.IncidentReadLink.With(), page.AbsoluteUri)
            {
                Link = page,
                LinkName = CloudTexts.IncidentReadLinkName.Format(new TextValue("id", shownId)),
            });
        }

        return facts;
    }

    private static Phrase Summary(Incident incident, string shownId, int count)
    {
        TextValue named = new("id", shownId);
        TextValue alerts = new("alerts", CloudTexts.IncidentReadAlerts.FormatCount(count));
        if (incident.IsOpen)
        {
            return CloudTexts.IncidentReadOpen.With(named, alerts);
        }

        if (string.Equals(incident.Status, Resolved, StringComparison.Ordinal))
        {
            return CloudTexts.IncidentReadResolved.With(named, alerts);
        }

        return incident.RedirectedTo.Length > 0
            ? CloudTexts.IncidentReadMerged.With(named, new TextValue("into", incident.RedirectedTo), alerts)
            : CloudTexts.IncidentReadStatus.With(named, new TextValue("status", StatusOf(incident)), alerts);
    }

    private static IReadOnlyList<string> Row(IncidentAlert alert) =>
    [
        alert.Id,
        alert.Title,
        IncidentSeverities.Name(alert.Severity),
        alert.Status,
        alert.SourceName,
        string.Join(StepTable.ListSeparator, alert.Devices),
        string.Join(StepTable.ListSeparator, alert.Users),
        Time(alert.Created),
    ];

    // Graph's status, or unknown when it gave none.
    private static string StatusOf(Incident incident) => incident.Status.Length > 0 ? incident.Status : CloudTexts.IncidentReadUnknown.Format();

    // Graph's classification or determination: unknown is its word for one not set yet.
    private static string Given(string value) => value is "" or IncidentVerdicts.NotSet or "unknownFutureValue" ? CloudTexts.IncidentReadNotSet.Format() : value;

    private static string Time(DateTimeOffset? when) =>
        when?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty;
}
