using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;

namespace LibreDevOps.Ldo.App.ConditionalAccess;

/// <summary>
/// One Conditional Access policy on its page: who and what it applies to, what it requires and
/// what it does to the session, in short, and all of it when chosen, with names for its ids once
/// they are read.
/// </summary>
public sealed partial class ConditionalAccessRowViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>How recent a change is marked.</summary>
    public static readonly TimeSpan Recent = TimeSpan.FromDays(7);

    private const string Dash = "-";
    private readonly TimeZoneInfo zone;
    private readonly string searched;

    /// <summary>Makes the row.</summary>
    /// <param name="policy">The policy.</param>
    /// <param name="now">The time now, for how recent a change is.</param>
    /// <param name="zone">The time zone its times are shown in.</param>
    public ConditionalAccessRowViewModel(ConditionalAccessPolicy policy, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(policy);
        Policy = policy;
        this.zone = zone;
        StateText = PolicyWords.State(policy.State);
        StateKey = policy.State switch
        {
            PolicyState.On => "ON",
            PolicyState.ReportOnly => "REPORT",
            PolicyState.Off => "OFF",
            _ => "OFF",
        };
        UsersText = PolicyWords.Users(policy);
        AppsText = PolicyWords.Apps(policy);
        GrantText = PolicyWords.Grant(policy);
        SessionText = PolicyWords.Session(policy.Session);
        ChangedText = policy.Changed is { } changed ? When(changed) : Dash;
        IsRecent = policy.Changed is { } at && now - at <= Recent;
        Facts = Detail(PolicyNamesNone);
        searched = string.Join(' ', policy.Name, StateText, UsersText, AppsText, GrantText, SessionText, policy.Id);
    }

    /// <summary>The policy.</summary>
    public ConditionalAccessPolicy Policy { get; }

    /// <summary>Its id.</summary>
    public string Id => Policy.Id;

    /// <summary>Its name.</summary>
    public string Name => Policy.Name;

    /// <summary>Its state in words.</summary>
    public string StateText { get; }

    /// <summary>Its state, for the view's colours: ON, REPORT or OFF.</summary>
    public string StateKey { get; }

    /// <summary>Who it applies to, in short.</summary>
    public string UsersText { get; }

    /// <summary>The apps it applies to, in short.</summary>
    public string AppsText { get; }

    /// <summary>What it requires.</summary>
    public string GrantText { get; }

    /// <summary>What it does to the session.</summary>
    public string SessionText { get; }

    /// <summary>When it was last changed.</summary>
    public string ChangedText { get; }

    /// <summary>Whether it was changed within the last week.</summary>
    public bool IsRecent { get; }

    /// <summary>All of it, for when it is chosen: ids are named once the names are read.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<DetailFact> Facts { get; private set; }

    private static PolicyNames PolicyNamesNone { get; } = new(new Dictionary<string, string>(), []);

    /// <summary>Shows the policy again with names for its ids.</summary>
    /// <param name="names">The names read.</param>
    public void ShowNames(PolicyNames names) => Facts = Detail(names);

    /// <summary>Whether a word typed is in its name, state, targets, grants or session.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is.</returns>
    public bool Holds(string word) => searched.Contains(word, StringComparison.OrdinalIgnoreCase);

    private List<DetailFact> Detail(PolicyNames names)
    {
        ConditionalAccessPolicy policy = Policy;
        List<DetailFact> facts = [new(AppTexts.CaFactState.Format(), StateText)];
        Add(facts, AppTexts.CaFactUsers, policy.Users.Include.Count > 0 ? PolicyWords.Named(policy.Users.Include, names) : AppTexts.CaNone.Format());
        Add(facts, AppTexts.CaFactUsersOut, PolicyWords.Named(policy.Users.Exclude, names));
        Add(facts, AppTexts.CaFactGroups, PolicyWords.Named(policy.Groups.Include, names));
        Add(facts, AppTexts.CaFactGroupsOut, PolicyWords.Named(policy.Groups.Exclude, names));
        Add(facts, AppTexts.CaFactRoles, PolicyWords.Named(policy.Roles.Include, names));
        Add(facts, AppTexts.CaFactRolesOut, PolicyWords.Named(policy.Roles.Exclude, names));
        Add(facts, AppTexts.CaFactApps, Targets(policy.Applications.Include, AppTexts.CaAllApps, names));
        Add(facts, AppTexts.CaFactAppsOut, Targets(policy.Applications.Exclude, AppTexts.CaAllApps, names));
        Add(facts, AppTexts.CaFactActions, string.Join(", ", policy.UserActions.Select(PolicyWords.Word)));
        Add(facts, AppTexts.CaFactClients, string.Join(", ", policy.ClientApps.Select(PolicyWords.Word)));
        Add(facts, AppTexts.CaFactPlatforms, string.Join(", ", policy.Platforms.Include.Select(PolicyWords.Word)));
        Add(facts, AppTexts.CaFactPlatformsOut, string.Join(", ", policy.Platforms.Exclude.Select(PolicyWords.Word)));
        Add(facts, AppTexts.CaFactLocations, Targets(policy.Locations.Include, AppTexts.CaAnyLocation, names));
        Add(facts, AppTexts.CaFactLocationsOut, Targets(policy.Locations.Exclude, AppTexts.CaAnyLocation, names));
        Add(facts, AppTexts.CaFactSignInRisk, string.Join(", ", policy.SignInRisk));
        Add(facts, AppTexts.CaFactUserRisk, string.Join(", ", policy.UserRisk));
        Add(facts, AppTexts.CaFactDevices, policy.DeviceFilter);
        Add(facts, AppTexts.CaFactGrant, GrantText);
        Add(facts, AppTexts.CaFactSession, SessionText);
        Add(facts, AppTexts.CaFactCreated, policy.Created is { } made ? When(made) : string.Empty);
        Add(facts, AppTexts.CaFactChanged, policy.Modified is { } changed ? When(changed) : string.Empty);
        Add(facts, AppTexts.CaFactId, policy.Id);
        return facts;
    }

    // A fact with nothing to say is left out, so a short policy reads short.
    private static void Add(List<DetailFact> facts, TextEntry label, string value)
    {
        if (value.Length > 0 && value != Dash)
        {
            facts.Add(new DetailFact(label.Format(), value));
        }
    }

    private static string Targets(IEnumerable<string> targets, TextEntry all, PolicyNames names) =>
        string.Join(", ", targets.Select(target => PolicyWords.IsId(target) ? names.Of(target) : PolicyWords.Word(target, all)));

    private string When(DateTimeOffset time) =>
        TimeZoneInfo.ConvertTime(time, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
