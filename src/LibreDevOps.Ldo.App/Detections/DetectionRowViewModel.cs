using System.Globalization;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;

namespace LibreDevOps.Ldo.App.Detections;

/// <summary>One custom detection rule, as the page lists it, with the rest of it to show when chosen.</summary>
public sealed class DetectionRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    private const string Dash = "-";

    /// <summary>Makes the row.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="now">The time now, for how long ago it changed.</param>
    /// <param name="zone">The person's time zone, for the times shown.</param>
    public DetectionRowViewModel(DetectionRule rule, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(rule);
        Rule = rule;
        StatusKey = rule.AutoDisabled ? "AUTO" : rule.Status.ToUpperInvariant() switch
        {
            "ENABLED" => "ENABLED",
            "DISABLED" => "DISABLED",
            _ => "OTHER",
        };
        StatusText = StatusKey switch
        {
            "AUTO" => AppTexts.DetectionsStatusAuto.Format(),
            "ENABLED" => AppTexts.DetectionsStatusEnabled.Format(),
            "DISABLED" => AppTexts.DetectionsStatusDisabled.Format(),
            _ => rule.Status.Length > 0 ? rule.Status : Dash,
        };
        BadgeText = StatusKey == "AUTO" ? AppTexts.DetectionsStatusOff.Format() : StatusText;
        ScheduleText = rule.Frequency == "PT0S" ? AppTexts.DetectionsContinuous.Format() : Capital(rule.Schedule);
        SeverityText = rule.Severity.Length > 0 ? Capital(rule.Severity) : Dash;
        Tactic = rule.Tactics.Count > 0 ? rule.Tactics[0] : Dash;
        Subline = string.Join("  \u00b7  ", new[] { Tactic, SeverityText, rule.Title }.Where(part => part.Length > 0 && part != Dash));
        ChangedText = rule.Modified is { } changed ? ApprovalRowViewModel.Ago(changed, now) : Dash;
        Facts =
        [
            new DetailFact(AppTexts.DetectionsRule.Format(), rule.DisplayName),
            new DetailFact(AppTexts.DetectionsId.Format(), rule.Id),
            new DetailFact(AppTexts.DetectionsStatus.Format(), StatusText),
            new DetailFact(AppTexts.DetectionsSchedule.Format(), ScheduleText),
            new DetailFact(AppTexts.DetectionsNextRun.Format(), Local(rule.NextRun, zone)),
            new DetailFact(AppTexts.DetectionsAlert.Format(), Or(rule.Title)),
            new DetailFact(AppTexts.DetectionsSeverity.Format(), SeverityText),
            new DetailFact(AppTexts.DetectionsTactics.Format(), Or(string.Join(", ", rule.Tactics))),
            new DetailFact(AppTexts.DetectionsTechniques.Format(), Or(string.Join(", ", rule.Techniques))),
            new DetailFact(AppTexts.DetectionsDescription.Format(), Or(rule.Description)),
            new DetailFact(AppTexts.DetectionsCreated.Format(), WhenBy(rule.Created, rule.CreatedBy, zone)),
            new DetailFact(AppTexts.DetectionsChanged.Format(), WhenBy(rule.Modified, rule.ModifiedBy, zone)),
        ];
    }

    /// <summary>The rule.</summary>
    public DetectionRule Rule { get; }

    /// <summary>Its id.</summary>
    public string Id => Rule.Id;

    /// <summary>Its name.</summary>
    public string Name => Rule.DisplayName;

    /// <summary>The alert it raises, or a dash.</summary>
    public string Title => Or(Rule.Title);

    /// <summary>ENABLED, DISABLED, AUTO or OTHER, for the view's badge.</summary>
    public string StatusKey { get; }

    /// <summary>Its status, in words.</summary>
    public string StatusText { get; }

    /// <summary>Its status in its row, shorter where it has to be.</summary>
    public string BadgeText { get; }

    /// <summary>Its first tactic, its alert's severity and its alert, for under its name.</summary>
    public string Subline { get; }

    /// <summary>How often it runs, in words.</summary>
    public string ScheduleText { get; }

    /// <summary>Its alert's severity.</summary>
    public string SeverityText { get; }

    /// <summary>Its first tactic, or a dash.</summary>
    public string Tactic { get; }

    /// <summary>How long ago it changed.</summary>
    public string ChangedText { get; }

    /// <summary>Who changed it last, or a dash.</summary>
    public string ChangedBy => Or(Rule.ModifiedBy);

    /// <summary>Its query.</summary>
    public string Query => Rule.Query;

    /// <summary>Whether Defender turned it off itself.</summary>
    public bool IsAutoDisabled => Rule.AutoDisabled;

    /// <summary>Its facts.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Whether a word typed is in its name, alert, id, tactics or query, whatever its case.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it holds it.</returns>
    public bool Holds(string word) =>
        new[] { Name, Rule.Title, Id, string.Join(' ', Rule.Tactics), string.Join(' ', Rule.Techniques), Query, ChangedBy }
            .Any(text => text.Contains(word, StringComparison.OrdinalIgnoreCase));

    private static string Or(string text) => text.Length > 0 ? text : Dash;

    private static string Capital(string text) => text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;

    private static string Local(DateTimeOffset? when, TimeZoneInfo zone) =>
        when is { } time ? TimeZoneInfo.ConvertTime(time, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Dash;

    private static string WhenBy(DateTimeOffset? when, string who, TimeZoneInfo zone) =>
        AppTexts.DetectionsWhenBy.Format(new TextValue("when", Local(when, zone)), new TextValue("who", Or(who)));
}
