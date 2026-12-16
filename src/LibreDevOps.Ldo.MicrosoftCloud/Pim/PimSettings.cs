using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>What a role's PIM policy asks of an activation, and how long an administrator may assign it for.</summary>
/// <param name="Key">The role.</param>
/// <param name="MaxActivation">The longest an activation may last, as PIM wrote it (PT8H); empty when the policy does not say.</param>
/// <param name="RequiresMfa">Activating needs multifactor authentication.</param>
/// <param name="RequiresReason">Activating needs a reason.</param>
/// <param name="RequiresTicket">Activating needs a ticket number.</param>
/// <param name="RequiresApproval">An approver must agree before it is active.</param>
/// <param name="Approvers">Who can approve: names where the policy gives them, else ids.</param>
/// <param name="AuthenticationContext">The Conditional Access authentication context an activation must meet, else empty.</param>
/// <param name="EligibleExpiry">How long an administrator may make someone eligible for: empty, permanent allowed, a duration, or required.</param>
/// <param name="ActiveExpiry">The same for an outright assignment.</param>
/// <param name="Rules">The policy's rules, one for each id.</param>
public sealed record PimSettings(RoleKey Key, string MaxActivation, bool RequiresMfa, bool RequiresReason, bool RequiresTicket,
    bool RequiresApproval, IReadOnlyList<string> Approvers, string AuthenticationContext, string EligibleExpiry,
    string ActiveExpiry, IReadOnlyList<JsonElement> Rules)
{
    /// <summary>The longest an activation may last, or null when the policy does not say.</summary>
    public TimeSpan? Longest => Durations.TryParseIso(MaxActivation, out TimeSpan span) ? span : null;

    /// <summary>What Microsoft will check of an activation that the app cannot: approval, MFA, an authentication context.</summary>
    /// <param name="name">The role's name, as the notes give it.</param>
    /// <returns>A note for each, in that order.</returns>
    public IReadOnlyList<string> NotesFor(string name)
    {
        TextValue role = new("name", name);
        List<string> notes = [];
        if (RequiresApproval)
        {
            notes.Add((Approvers.Count > 0
                ? CloudTexts.PimNoteApprovalBy.With(role, new TextValue("approvers", string.Join(", ", Approvers)))
                : CloudTexts.PimNoteApproval.With(role)).ToString());
        }

        if (RequiresMfa)
        {
            notes.Add(CloudTexts.PimNoteMfa.With(role).ToString());
        }

        if (AuthenticationContext.Length > 0)
        {
            notes.Add(CloudTexts.PimNoteContext.With(role, new TextValue("claim", AuthenticationContext)).ToString());
        }

        return notes;
    }
}

/// <summary>A role's settings, or why they could not be read.</summary>
/// <param name="Key">The role.</param>
/// <param name="Settings">The settings, or null.</param>
/// <param name="Problem">Why they could not be read, or null.</param>
public sealed record SettingsRead(RoleKey Key, PimSettings? Settings, Problem? Problem);
