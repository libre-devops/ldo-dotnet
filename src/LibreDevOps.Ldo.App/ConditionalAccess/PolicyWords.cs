using System.Globalization;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;

namespace LibreDevOps.Ldo.App.ConditionalAccess;

/// <summary>A Conditional Access policy's parts in words: its state, targets, grants and session.</summary>
internal static class PolicyWords
{
    /// <summary>The state, as the portal names it.</summary>
    /// <param name="state">The state.</param>
    /// <returns>Its name.</returns>
    public static string State(PolicyState state) => (state switch
    {
        PolicyState.On => AppTexts.CaStateOn,
        PolicyState.ReportOnly => AppTexts.CaStateReport,
        PolicyState.Off => AppTexts.CaStateOff,
        _ => AppTexts.CaStateOff,
    }).Format();

    /// <summary>Who a policy applies to, in short: the words it uses, or how many of each, and how many are excluded.</summary>
    /// <param name="policy">The policy.</param>
    /// <returns>The summary.</returns>
    public static string Users(ConditionalAccessPolicy policy)
    {
        List<string> parts = [.. policy.Users.Include.Where(id => !IsId(id)).Select(Word)];
        AddCount(parts, policy.Users.Include.Count(IsId), AppTexts.CaUsers);
        AddCount(parts, policy.Groups.Include.Count, AppTexts.CaGroups);
        AddCount(parts, policy.Roles.Include.Count, AppTexts.CaRoles);
        int excluded = policy.Users.Exclude.Count + policy.Groups.Exclude.Count + policy.Roles.Exclude.Count;
        return Excluding(parts, excluded);
    }

    /// <summary>The apps a policy applies to, in short, or its user actions.</summary>
    /// <param name="policy">The policy.</param>
    /// <returns>The summary.</returns>
    public static string Apps(ConditionalAccessPolicy policy)
    {
        List<string> parts = [.. policy.Applications.Include.Where(id => !IsId(id)).Select(word => Word(word, AppTexts.CaAllApps)), .. policy.UserActions.Select(Word)];
        AddCount(parts, policy.Applications.Include.Count(IsId), AppTexts.CaApps);
        return Excluding(parts, policy.Applications.Exclude.Count);
    }

    /// <summary>What a policy requires: its grants joined by and or or, with any authentication strength.</summary>
    /// <param name="policy">The policy.</param>
    /// <returns>The grants, or a dash for none.</returns>
    public static string Grant(ConditionalAccessPolicy policy)
    {
        List<string> grants = [.. policy.Grants.Select(Word)];
        if (policy.AuthenticationStrength.Length > 0)
        {
            grants.Add(AppTexts.CaStrength.Format(new TextValue("name", policy.AuthenticationStrength)));
        }

        string joiner = $" {(policy.GrantOperator == "AND" ? AppTexts.CaAnd : AppTexts.CaOr).Format()} ";
        string text = string.Join(joiner, grants);
        return text.Length > 0 ? Capitalised(text) : "-";
    }

    /// <summary>What a policy does to the session, or a dash for nothing.</summary>
    /// <param name="session">The session controls.</param>
    /// <returns>The controls in words.</returns>
    public static string Session(SessionControls session)
    {
        List<string> parts = [];
        if (session.SignInEveryTime)
        {
            parts.Add(AppTexts.CaEveryTime.Format());
        }
        else if (session.SignInEvery is { } every)
        {
            parts.Add(every.Ticks % TimeSpan.TicksPerDay == 0 && every >= TimeSpan.FromDays(1)
                ? AppTexts.CaEveryDays.FormatCount(every.Days)
                : AppTexts.CaEveryHours.FormatCount((int)every.TotalHours));
        }

        if (session.PersistentBrowser.Length > 0)
        {
            parts.Add(AppTexts.CaBrowser.Format(new TextValue("mode", session.PersistentBrowser)));
        }

        if (session.AppEnforced)
        {
            parts.Add(AppTexts.CaAppEnforced.Format());
        }

        if (session.CloudApps.Length > 0)
        {
            parts.Add(AppTexts.CaCloudApps.Format(new TextValue("control", session.CloudApps)));
        }

        if (session.ResilienceDefaultsOff)
        {
            parts.Add(AppTexts.CaResilienceOff.Format());
        }

        return parts.Count > 0 ? Capitalised(string.Join(", ", parts)) : "-";
    }

    /// <summary>A list of targets with each id named, and words such as All said as the portal says them.</summary>
    /// <param name="targets">The targets.</param>
    /// <param name="names">The names known.</param>
    /// <returns>The targets in words, joined.</returns>
    public static string Named(IEnumerable<string> targets, PolicyNames names) =>
        string.Join(", ", targets.Select(target => IsId(target) ? names.Of(target) : Word(target)));

    /// <summary>A word Graph uses for a target, a grant or a client, as the portal says it; anything else as it is.</summary>
    /// <param name="word">The word.</param>
    /// <returns>It in words.</returns>
    public static string Word(string word) => word switch
    {
        "All" => AppTexts.CaAllUsers.Format(),
        "None" or "none" => AppTexts.CaNone.Format(),
        "GuestsOrExternalUsers" => AppTexts.CaGuests.Format(),
        "Office365" => AppTexts.CaOffice.Format(),
        "MicrosoftAdminPortals" => AppTexts.CaAdminPortals.Format(),
        "urn:user:registersecurityinfo" => AppTexts.CaRegisterSecurity.Format(),
        "urn:user:registerdevice" => AppTexts.CaRegisterDevice.Format(),
        "AllTrusted" => AppTexts.CaTrustedLocations.Format(),
        "all" => AppTexts.CaAny.Format(),
        "block" => AppTexts.CaBlock.Format(),
        "mfa" => AppTexts.CaMfa.Format(),
        "compliantDevice" => AppTexts.CaCompliantDevice.Format(),
        "domainJoinedDevice" => AppTexts.CaHybridDevice.Format(),
        "approvedApplication" => AppTexts.CaApprovedApp.Format(),
        "compliantApplication" => AppTexts.CaProtectedApp.Format(),
        "passwordChange" => AppTexts.CaPasswordChange.Format(),
        "termsOfUse" => AppTexts.CaTermsOfUse.Format(),
        _ => word,
    };

    /// <summary>All for apps reads as all apps, and for locations as any location.</summary>
    /// <param name="word">The word.</param>
    /// <param name="all">What All means here.</param>
    /// <returns>It in words.</returns>
    public static string Word(string word, TextEntry all) => word == "All" ? all.Format() : Word(word);

    /// <summary>Whether a target is an id, to be named, rather than a word.</summary>
    /// <param name="target">The target.</param>
    /// <returns>Whether it is an id.</returns>
    public static bool IsId(string target) => Guid.TryParseExact(target, "D", out _);

    private static void AddCount(List<string> parts, int count, TextEntry entry)
    {
        if (count > 0)
        {
            parts.Add(entry.FormatCount(count));
        }
    }

    private static string Excluding(List<string> parts, int excluded)
    {
        string targets = parts.Count > 0 ? string.Join(", ", parts) : AppTexts.CaNone.Format();
        return excluded > 0 ? AppTexts.CaExcluded.Format(new TextValue("targets", targets), new TextValue("count", excluded)) : targets;
    }

    private static string Capitalised(string text) => string.Concat(text[..1].ToUpper(CultureInfo.CurrentCulture), text[1..]);
}
