using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// What a person asks of one or more incidents: an owner, a status, what they were, why they were
/// resolved, tags to add or take away, and a comment. Anything left null is left as it is.
/// </summary>
public sealed record IncidentAsk
{
    /// <summary>The owner to give: a name, or empty for nobody; null leaves the owner.</summary>
    public string? Owner { get; init; }

    /// <summary>Whether the owner is whoever is signed in, read when the plan is made.</summary>
    public bool OwnerIsMe { get; init; }

    /// <summary>The status to give, as Graph writes it: active, inProgress or resolved; null leaves it.</summary>
    public string? Status { get; init; }

    /// <summary>What they were, as Graph writes it; null leaves it. Given with <see cref="Determination" />.</summary>
    public string? Classification { get; init; }

    /// <summary>The determination under the classification, as Graph writes it.</summary>
    public string? Determination { get; init; }

    /// <summary>Why they were resolved: only with the status resolved; null leaves it.</summary>
    public string? ResolvingComment { get; init; }

    /// <summary>The tags to add.</summary>
    public IReadOnlyList<string> AddTags { get; init; } = [];

    /// <summary>The tags to take away.</summary>
    public IReadOnlyList<string> RemoveTags { get; init; } = [];

    /// <summary>A comment to add; null adds none.</summary>
    public string? Comment { get; init; }

    /// <summary>What is wrong with the ask, or null when it can be planned.</summary>
    /// <returns>The problem, or null.</returns>
    public Phrase? Problem()
    {
        if (!AsksFields() && !AsksVerdict() && !AsksTagsOrComment())
        {
            return CloudTexts.IncidentAskNothing.With();
        }

        if (Status is not null && !IncidentVerdicts.Statuses.Contains(Status, StringComparer.Ordinal))
        {
            return CloudTexts.IncidentAskStatus.With(new TextValue("status", Status));
        }

        if (VerdictProblem() is { } verdict)
        {
            return verdict;
        }

        if (ResolvingComment is not null && Status != "resolved")
        {
            return CloudTexts.IncidentAskResolvingOnly.With();
        }

        if (!AllOneLine())
        {
            return CloudTexts.IncidentAskOneLine.With();
        }

        return AddTags.Intersect(RemoveTags, StringComparer.OrdinalIgnoreCase).FirstOrDefault() is { } both ? CloudTexts.IncidentAskTagBoth.With(new TextValue("tag", both)) : null;
    }

    private bool AllOneLine() => OneLine(Owner) && AddTags.Concat(RemoveTags).All(tag => tag.Trim().Length > 0 && OneLine(tag));

    private bool AsksFields() => OwnerIsMe || Owner is not null || Status is not null;

    private bool AsksVerdict() => Classification is not null || Determination is not null || ResolvingComment is not null;

    private bool AsksTagsOrComment() => AddTags.Count > 0 || RemoveTags.Count > 0 || !string.IsNullOrWhiteSpace(Comment);

    private Phrase? VerdictProblem()
    {
        if (Classification is null)
        {
            return Determination is null ? null : CloudTexts.IncidentAskDeterminationAlone.With();
        }

        if (!IncidentVerdicts.Classifications.Contains(Classification, StringComparer.Ordinal))
        {
            return CloudTexts.IncidentAskClassification.With(new TextValue("classification", Classification));
        }

        IReadOnlyList<string> allowed = IncidentVerdicts.DeterminationsOf(Classification);
        return Classification == IncidentVerdicts.NotSet
            ? (Determination is null or IncidentVerdicts.NotSet ? null : CloudTexts.IncidentAskDetermination.With(new TextValue("classification", Classification)))
            : Determination is not null && allowed.Contains(Determination, StringComparer.Ordinal) ? null : CloudTexts.IncidentAskDetermination.With(new TextValue("classification", Classification));
    }

    private static bool OneLine(string? text) => text is null || !text.Any(char.IsControl);
}

/// <summary>The statuses a person may give an incident, the classifications, and the determinations each takes.</summary>
public static class IncidentVerdicts
{
    /// <summary>Graph's value for a classification or determination not given.</summary>
    public const string NotSet = "unknown";

    /// <summary>The statuses a person may give: awaiting action is Defender Experts' own, and merged is Graph's.</summary>
    public static IReadOnlyList<string> Statuses { get; } = ["active", "inProgress", "resolved"];

    /// <summary>The classifications, the one not given last.</summary>
    public static IReadOnlyList<string> Classifications { get; } = ["truePositive", "informationalExpectedActivity", "falsePositive", NotSet];

    /// <summary>The determinations a classification takes, as Graph's update writes them.</summary>
    /// <param name="classification">The classification.</param>
    /// <returns>Its determinations; for one not given, only "unknown".</returns>
    public static IReadOnlyList<string> DeterminationsOf(string classification) => classification switch
    {
        "truePositive" => ["multiStagedAttack", "maliciousUserActivity", "compromisedAccount", "malware", "phishing", "unwantedSoftware", "other"],
        "informationalExpectedActivity" => ["securityTesting", "lineOfBusinessApplication", "confirmedActivity", "other"],
        "falsePositive" => ["notMalicious", "notEnoughDataToValidate", "other"],
        _ => [NotSet],
    };
}
