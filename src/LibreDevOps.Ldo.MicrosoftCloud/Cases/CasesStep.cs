using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Cases;

/// <summary>
/// A runbook step that reads Defender XDR's cases, as the Cases page does, changing nothing, and
/// lists the open ones it is asked for: those overdue or due within a day, those nobody owns, or
/// all of them. A case is open unless its status, one of the tenant's own names, starts with
/// Closed or Resolved. It is overdue or due within a day when its due date is, or when a service
/// level it is held to is breached, at risk (as the Cases page marks it) or breaches within a day.
/// Any case listed needs a look. Each row leads to the incident's page in the Defender portal, for
/// a case Defender made for an incident.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="dependsOn">The steps it waits for.</param>
/// <param name="reader">Reads the cases.</param>
/// <param name="clock">Tells the time, which due dates and service levels are measured from.</param>
/// <param name="show">Which open cases it lists.</param>
public sealed class CasesStep(
    string id,
    Phrase name,
    Phrase purpose,
    IReadOnlyList<string> dependsOn,
    CaseReader reader,
    TimeProvider clock,
    CaseFilter show = CaseFilter.Overdue)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The most cases the table lists; the summary counts them all.</summary>
    public const int MostRows = 500;

    /// <summary>How soon a case due counts as due: within a day.</summary>
    public static readonly TimeSpan Soon = TimeSpan.FromDays(1);

    // The words a closed status starts with: a case's status is one of the tenant's own names, and
    // Graph says nothing else of whether it is closed.
    private static readonly string[] ClosedWords = ["closed", "resolved"];

    // The service levels still counting down, whose breach time is ahead or just past.
    private static readonly string[] Running = ["active", "atRisk", "breached"];

    /// <summary>
    /// The columns of its table, in order: what a step after it may be given. Severity is an
    /// incident's case's severity, or a case a person made's priority; Incident is empty for a case
    /// a person made.
    /// </summary>
    public static IReadOnlyList<string> Columns { get; } = ["Case", "Status", "SLA", "Due", "Severity", "Owner", "Incident", "Updated"];

    /// <summary>Which open cases it lists.</summary>
    public CaseFilter Show { get; } = show;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } = [new StepFact(CloudTexts.CaseStepShow.With(), Shown(show))];

    /// <summary>Whether a case is open: its status does not start with Closed or Resolved, whatever its case.</summary>
    /// <param name="item">The case.</param>
    /// <returns>Whether it is open.</returns>
    public static bool IsOpen(SecurityCase item)
    {
        ArgumentNullException.ThrowIfNull(item);
        string status = item.Status.Trim();
        return !ClosedWords.Any(word => status.StartsWith(word, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Whether a case is overdue or due within a day of a time: its due date is, or a service level
    /// it is held to is breached, at risk, or breaches within a day. One paused or completed is not
    /// counting down, and is left out.
    /// </summary>
    /// <param name="item">The case.</param>
    /// <param name="now">The time it is measured from.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsDue(SecurityCase item, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(item);
        DateTimeOffset soon = now + Soon;
        return item.Due <= soon || item.Slas.Any(sla => sla.IsBreached || sla.IsAtRisk || (Running.Contains(sla.Status, StringComparer.Ordinal) && sla.BreachAt <= soon));
    }

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        IReadOnlyList<SecurityCase> cases = await reader.ListAsync(cancellationToken).ConfigureAwait(false);
        DateTimeOffset now = clock.GetUtcNow();
        SecurityCase[] listed =
        [
            .. cases.Where(IsOpen)
                .Where(item => Show switch
                {
                    CaseFilter.Overdue => IsDue(item, now),
                    CaseFilter.Unassigned => item.AssignedTo.Trim().Length == 0,
                    CaseFilter.AllOpen or _ => true,
                })
                .OrderBy(item => item.WorstSla?.Rank ?? int.MaxValue)
                .ThenBy(item => Deadline(item) ?? DateTimeOffset.MaxValue)
                .ThenByDescending(item => item.Modified ?? item.Created ?? DateTimeOffset.MinValue),
        ];
        List<StepFact> facts = [];
        if (listed.Length > MostRows)
        {
            facts.Add(new StepFact(CloudTexts.CaseStepListed.With(), CloudTexts.CaseStepListedFirst.Format(new TextValue("most", MostRows), new TextValue("count", listed.Length))));
        }

        SecurityCase[] rows = [.. listed.Take(MostRows)];
        StepTable table = new(Columns, [.. rows.Select(item => Row(item, now))])
        {
            Links = [.. rows.Select(item => item.IncidentUrl)],
            LinksTo = CloudTexts.IncidentStepPortal.With(),
        };
        return new StepOutcome(Summary(listed.Length), facts, table, NeedsAttention: listed.Length > 0);
    }

    // The earliest a case is due: its due date, or the breach time of a service level still counting down.
    private static DateTimeOffset? Deadline(SecurityCase item) =>
        item.Slas.Where(sla => Running.Contains(sla.Status, StringComparer.Ordinal)).Select(sla => sla.BreachAt).Append(item.Due).Where(when => when is not null).Min();

    private static IReadOnlyList<string> Row(SecurityCase item, DateTimeOffset now) =>
    [
        item.DisplayName,
        item.Status,
        item.WorstSla is { } sla ? Said(sla, now) : string.Empty,
        Time(item.Due),
        Capital(item.Kind == CaseKind.Incident ? item.Severity : item.Priority),
        item.AssignedTo,
        item.Kind == CaseKind.Incident ? item.IncidentId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty : string.Empty,
        Time(item.Modified ?? item.Created),
    ];

    // How a service level stands, as the Cases page says it.
    private static string Said(CaseSla sla, DateTimeOffset now) => sla.Status switch
    {
        "breached" => CloudTexts.CaseStepSlaBreached.Format(new TextValue("span", Span(now - (sla.BreachAt ?? now)))),
        "atRisk" => CloudTexts.CaseStepSlaAtRisk.Format(new TextValue("span", Span((sla.BreachAt ?? now) - now))),
        "active" => CloudTexts.CaseStepSlaActive.Format(new TextValue("span", Span((sla.BreachAt ?? now) - now))),
        "paused" => CloudTexts.CaseStepSlaPaused.Format(),
        "completedMet" => CloudTexts.CaseStepSlaMet.Format(),
        "completedBreached" => CloudTexts.CaseStepSlaClosedBreached.Format(),
        _ => sla.Status,
    };

    // A span as the Cases page says it: "22 min", "1 h 10 min", "3 d".
    private static string Span(TimeSpan span)
    {
        int minutes = Math.Max(0, (int)span.TotalMinutes);
        return minutes switch
        {
            < 60 => CloudTexts.CaseStepSpanMinutes.Format(new TextValue("minutes", minutes)),
            < 60 * 24 => CloudTexts.CaseStepSpanHours.Format(new TextValue("hours", minutes / 60), new TextValue("minutes", minutes % 60)),
            _ => CloudTexts.CaseStepSpanDays.Format(new TextValue("days", minutes / (60 * 24))),
        };
    }

    // Graph's word for a severity or priority with a capital, as the Cases page shows it.
    private static string Capital(string text) => text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;

    private static string Time(DateTimeOffset? when) =>
        when?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Shown(CaseFilter show) => (show switch
    {
        CaseFilter.Unassigned => CloudTexts.CaseStepShowUnassigned,
        CaseFilter.AllOpen => CloudTexts.CaseStepShowOpen,
        CaseFilter.Overdue or _ => CloudTexts.CaseStepShowSla,
    }).Format();

    private Phrase Summary(int count)
    {
        (TextEntry none, TextEntry one, TextEntry many) = Show switch
        {
            CaseFilter.Unassigned => (CloudTexts.CaseStepNoneUnassigned, CloudTexts.CaseStepOneUnassigned, CloudTexts.CaseStepManyUnassigned),
            CaseFilter.AllOpen => (CloudTexts.CaseStepNoneOpen, CloudTexts.CaseStepOneOpen, CloudTexts.CaseStepManyOpen),
            CaseFilter.Overdue or _ => (CloudTexts.CaseStepNoneSla, CloudTexts.CaseStepOneSla, CloudTexts.CaseStepManySla),
        };
        return count switch
        {
            0 => none.With(),
            1 => one.With(),
            _ => many.With(new TextValue("count", count)),
        };
    }
}
