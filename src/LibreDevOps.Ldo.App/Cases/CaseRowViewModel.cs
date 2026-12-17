using System.Globalization;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;

namespace LibreDevOps.Ldo.App.Cases;

/// <summary>One case, as the page lists it, with the rest of it to show when chosen.</summary>
public sealed class CaseRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    private const string Dash = "-";

    /// <summary>Makes the row.</summary>
    /// <param name="item">The case.</param>
    /// <param name="now">The time now, for how long ago and how long left.</param>
    /// <param name="zone">The person's time zone, for the times shown.</param>
    public CaseRowViewModel(SecurityCase item, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        Case = item;
        KindText = item.Kind switch
        {
            CaseKind.Incident => AppTexts.CasesKindIncident.Format(new TextValue("id", item.IncidentId?.ToString(CultureInfo.InvariantCulture) ?? Dash)),
            CaseKind.Generic => AppTexts.CasesKindGeneric.Format(),
            CaseKind.Other or _ => AppTexts.CasesKindOther.Format(),
        };
        Level = Capital(item.Kind == CaseKind.Incident ? item.Severity : item.Priority);
        LevelKey = (item.Kind == CaseKind.Incident ? item.Severity : item.Priority).ToUpperInvariant();
        IsUnassigned = item.AssignedTo.Length == 0;
        AssignedText = IsUnassigned ? AppTexts.CasesUnassigned.Format() : item.AssignedTo;
        SlaKey = SlaKeyOf(item.WorstSla);
        SlaText = item.WorstSla is { } sla ? Said(sla, now) : Dash;
        ChangedText = Approvals.ApprovalRowViewModel.Ago(item.Modified ?? item.Created, now);
        About = item.Kind == CaseKind.Incident && item.Summary.Length > 0 ? item.Summary : item.Description;
        Slas = [.. item.Slas.Select(each => new DetailFact(each.Name.Length > 0 ? each.Name : each.PolicyId, Said(each, now)))];
        Facts = FactsOf(item, zone);
    }

    /// <summary>The case.</summary>
    public SecurityCase Case { get; }

    /// <summary>Its ID.</summary>
    public string Id => Case.Id;

    /// <summary>Its name.</summary>
    public string Name => Case.DisplayName;

    /// <summary>Its status, one of the tenant's own.</summary>
    public string Status => Case.Status.Length > 0 ? Case.Status : Dash;

    /// <summary>"Incident 4127", or "Case" for one a person made.</summary>
    public string KindText { get; }

    /// <summary>An incident's severity or a person's case's priority, in words.</summary>
    public string Level { get; }

    /// <summary>The same, in capitals, for the view's colour.</summary>
    public string LevelKey { get; }

    /// <summary>Its kind and level, for under its name.</summary>
    public string Subline => Level.Length > 0 ? $"{KindText}  ·  {Level}" : KindText;

    /// <summary>Who has it, or that nobody does.</summary>
    public string AssignedText { get; }

    /// <summary>Whether nobody has it.</summary>
    public bool IsUnassigned { get; }

    /// <summary>BREACHED, RISK, OK, DONE or NONE, for the view's badge.</summary>
    public string SlaKey { get; }

    /// <summary>How its worst service level stands, in words.</summary>
    public string SlaText { get; }

    /// <summary>Whether a service level is breached or at risk.</summary>
    public bool NeedsLook => SlaKey is "BREACHED" or "RISK";

    /// <summary>How long ago it changed.</summary>
    public string ChangedText { get; }

    /// <summary>What it is about: an incident's summary, or a person's description.</summary>
    public string About { get; }

    /// <summary>Whether there is anything to say about it.</summary>
    public bool HasAbout => About.Length > 0;

    /// <summary>Each service level it is held to, worst first.</summary>
    public IReadOnlyList<DetailFact> Slas { get; }

    /// <summary>Whether it is held to any.</summary>
    public bool HasSlas => Slas.Count > 0;

    /// <summary>Its facts.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Whether a word typed is in its name, status, people, incident or ID, whatever its case.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it holds it.</returns>
    public bool Holds(string word) =>
        new[] { Name, Status, KindText, Level, Case.AssignedTo, Case.ModifiedBy, Case.CreatedBy, Id, About }
            .Any(text => text.Contains(word, StringComparison.OrdinalIgnoreCase));

    /// <summary>How long a span is, in words: "22 min", "1 h 10 min", "3 d".</summary>
    /// <param name="span">The span.</param>
    /// <returns>The words.</returns>
    internal static string Span(TimeSpan span)
    {
        int minutes = Math.Max(0, (int)span.TotalMinutes);
        return minutes switch
        {
            < 60 => AppTexts.CasesSpanMinutes.Format(new TextValue("minutes", minutes)),
            < 60 * 24 => AppTexts.CasesSpanHours.Format(new TextValue("hours", minutes / 60), new TextValue("minutes", minutes % 60)),
            _ => AppTexts.CasesSpanDays.Format(new TextValue("days", minutes / (60 * 24))),
        };
    }

    private static string SlaKeyOf(CaseSla? sla) => sla?.Status switch
    {
        null => "NONE",
        "breached" => "BREACHED",
        "atRisk" => "RISK",
        "active" or "paused" => "OK",
        _ => "DONE",
    };

    private static string Said(CaseSla sla, DateTimeOffset now) => sla.Status switch
    {
        "breached" => AppTexts.CasesSlaBreached.Format(new TextValue("span", Span(now - (sla.BreachAt ?? now)))),
        "atRisk" => AppTexts.CasesSlaAtRisk.Format(new TextValue("span", Span((sla.BreachAt ?? now) - now))),
        "active" => AppTexts.CasesSlaActive.Format(new TextValue("span", Span((sla.BreachAt ?? now) - now))),
        "paused" => AppTexts.CasesSlaPaused.Format(),
        "completedMet" => AppTexts.CasesSlaMet.Format(),
        "completedBreached" => AppTexts.CasesSlaClosedBreached.Format(),
        _ => sla.Status.Length > 0 ? sla.Status : Dash,
    };

    private List<DetailFact> FactsOf(SecurityCase item, TimeZoneInfo zone)
    {
        List<DetailFact> facts =
        [
            new(AppTexts.CasesId.Format(), item.Id),
            new(AppTexts.CasesKind.Format(), KindText),
            new(AppTexts.CasesStatus.Format(), Status),
            new((item.Kind == CaseKind.Incident ? AppTexts.CasesSeverity : AppTexts.CasesPriority).Format(), Or(Level)),
            new(AppTexts.CasesAssigned.Format(), AssignedText),
        ];
        if (item.Due is not null)
        {
            facts.Add(new(AppTexts.CasesDue.Format(), Local(item.Due, zone)));
        }

        if (item.AlertsTotal is { } total)
        {
            facts.Add(new(AppTexts.CasesAlerts.Format(), AppTexts.CasesAlertsCount.Format(new TextValue("active", item.AlertsActive ?? 0), new TextValue("total", total))));
        }

        if (item.AssetsTotal is { } assets)
        {
            facts.Add(new(AppTexts.CasesAssets.Format(), assets.ToString(CultureInfo.InvariantCulture)));
        }

        if (item.Kind == CaseKind.Incident && (Decided(item.Classification) || Decided(item.Determination)))
        {
            facts.Add(new(AppTexts.CasesVerdict.Format(), string.Join(", ", new[] { item.Classification, item.Determination }.Where(Decided))));
        }

        facts.Add(new(AppTexts.CasesCreated.Format(), WhenBy(item.Created, item.CreatedBy, zone)));
        facts.Add(new(AppTexts.CasesChanged.Format(), WhenBy(item.Modified, item.ModifiedBy, zone)));
        return facts;
    }

    private static bool Decided(string value) => value.Length > 0 && value != "unknown";

    private static string Or(string text) => text.Length > 0 ? text : Dash;

    private static string Capital(string text) => text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;

    private static string Local(DateTimeOffset? when, TimeZoneInfo zone) =>
        when is { } time ? TimeZoneInfo.ConvertTime(time, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Dash;

    private static string WhenBy(DateTimeOffset? when, string who, TimeZoneInfo zone) =>
        AppTexts.CasesWhenBy.Format(new TextValue("when", Local(when, zone)), new TextValue("who", Or(who)));
}
