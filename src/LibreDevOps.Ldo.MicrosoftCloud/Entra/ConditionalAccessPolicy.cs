using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>Whether a Conditional Access policy is enforced.</summary>
public enum PolicyState
{
    /// <summary>On, and enforced.</summary>
    On,

    /// <summary>Report-only: evaluated and logged, never enforced.</summary>
    ReportOnly,

    /// <summary>Off.</summary>
    Off,
}

/// <summary>What a condition takes in and what it leaves out, as Graph writes them: ids, or words such as All.</summary>
/// <param name="Include">What is taken in.</param>
/// <param name="Exclude">What is left out.</param>
public sealed record PolicyTargets(IReadOnlyList<string> Include, IReadOnlyList<string> Exclude)
{
    /// <summary>Nothing taken in or left out.</summary>
    public static readonly PolicyTargets None = new([], []);

    /// <summary>Whether it names anything at all.</summary>
    public bool IsEmpty => Include.Count == 0 && Exclude.Count == 0;

    /// <summary>Reads a pair of lists, such as includeUsers and excludeUsers.</summary>
    /// <param name="item">The object holding them.</param>
    /// <param name="include">The name of the list taken in.</param>
    /// <param name="exclude">The name of the list left out.</param>
    /// <returns>The targets.</returns>
    internal static PolicyTargets Read(JsonElement item, string include, string exclude) => new(Strings(item, include), Strings(item, exclude));

    /// <summary>The strings in a list, leaving out anything else.</summary>
    /// <param name="item">The object holding it.</param>
    /// <param name="name">The list's name.</param>
    /// <returns>The strings.</returns>
    internal static IReadOnlyList<string> Strings(JsonElement item, string name) =>
        [.. JsonFields.Items(item, name).Where(value => value.ValueKind == JsonValueKind.String).Select(value => value.GetString() ?? string.Empty).Where(value => value.Length > 0)];
}

/// <summary>What a policy does to a session: how often to sign in again, whether the browser stays signed in, and the rest.</summary>
/// <param name="SignInEvery">How long a sign-in lasts before another is asked for, or null.</param>
/// <param name="SignInEveryTime">Whether a sign-in is asked for every time.</param>
/// <param name="PersistentBrowser">Whether the browser stays signed in: always, never, or empty when the policy does not say.</param>
/// <param name="AppEnforced">Whether the app's own restrictions are used.</param>
/// <param name="CloudApps">Defender for Cloud Apps' control (such as monitorOnly or blockDownloads), or empty.</param>
/// <param name="ResilienceDefaultsOff">Whether Entra's resilience defaults are turned off.</param>
public sealed record SessionControls(TimeSpan? SignInEvery, bool SignInEveryTime, string PersistentBrowser, bool AppEnforced, string CloudApps, bool ResilienceDefaultsOff)
{
    /// <summary>Whether it controls anything.</summary>
    public bool IsEmpty => SignInEvery is null && !SignInEveryTime && PersistentBrowser.Length == 0 && !AppEnforced && CloudApps.Length == 0 && !ResilienceDefaultsOff;

    /// <summary>Reads a policy's sessionControls.</summary>
    /// <param name="item">The sessionControls object.</param>
    /// <returns>The controls.</returns>
    internal static SessionControls Read(JsonElement item)
    {
        JsonElement frequency = JsonFields.Mapping(item, "signInFrequency");
        bool frequencyOn = JsonFields.Flag(frequency, "isEnabled") == true;
        bool everyTime = frequencyOn && JsonFields.Text(frequency, "frequencyInterval") == "everyTime";
        TimeSpan? every = frequencyOn && !everyTime && JsonFields.Number(frequency, "value") is { } value and > 0
            ? JsonFields.Text(frequency, "type") == "days" ? TimeSpan.FromDays(value) : TimeSpan.FromHours(value)
            : null;
        JsonElement browser = JsonFields.Mapping(item, "persistentBrowser");
        JsonElement cloudApps = JsonFields.Mapping(item, "cloudAppSecurity");
        return new SessionControls(
            every,
            everyTime,
            JsonFields.Flag(browser, "isEnabled") == true ? JsonFields.Text(browser, "mode") : string.Empty,
            JsonFields.Flag(JsonFields.Mapping(item, "applicationEnforcedRestrictions"), "isEnabled") == true,
            JsonFields.Flag(cloudApps, "isEnabled") == true ? JsonFields.Text(cloudApps, "cloudAppSecurityType") : string.Empty,
            JsonFields.Flag(item, "disableResilienceDefaults") == true);
    }
}

/// <summary>
/// A Conditional Access policy, as <c>ldo entra ca-policies</c> reads it: who and what it applies
/// to, under which conditions, what it requires, and what it does to the session.
/// </summary>
/// <param name="Id">Its id.</param>
/// <param name="Name">Its display name.</param>
/// <param name="State">Whether it is on, report-only or off.</param>
/// <param name="Users">The users it takes in and leaves out: ids, or All, None or GuestsOrExternalUsers.</param>
/// <param name="Groups">The groups it takes in and leaves out.</param>
/// <param name="Roles">The directory roles it takes in and leaves out, by template id.</param>
/// <param name="Applications">The apps it takes in and leaves out: app ids, or All, None, Office365 or MicrosoftAdminPortals.</param>
/// <param name="UserActions">User actions it applies to instead of apps, such as registering security information.</param>
/// <param name="ClientApps">The kinds of client it applies to: all, browser, mobileAppsAndDesktopClients, exchangeActiveSync or other.</param>
/// <param name="Platforms">The device platforms it takes in and leaves out.</param>
/// <param name="Locations">The locations it takes in and leaves out: named location ids, or All or AllTrusted.</param>
/// <param name="SignInRisk">The sign-in risk levels it applies at.</param>
/// <param name="UserRisk">The user risk levels it applies at.</param>
/// <param name="DeviceFilter">Its device filter, as a rule with include or exclude before it, or empty.</param>
/// <param name="Grants">What it requires: block, mfa, compliantDevice and so on, with custom factors and terms of use.</param>
/// <param name="GrantOperator">Whether all its grants are needed (AND) or one (OR).</param>
/// <param name="AuthenticationStrength">The authentication strength it requires, by name, or empty.</param>
/// <param name="Session">What it does to the session.</param>
/// <param name="Created">When it was made.</param>
/// <param name="Modified">When it was last changed, or null when it never was.</param>
public sealed record ConditionalAccessPolicy(
    string Id,
    string Name,
    PolicyState State,
    PolicyTargets Users,
    PolicyTargets Groups,
    PolicyTargets Roles,
    PolicyTargets Applications,
    IReadOnlyList<string> UserActions,
    IReadOnlyList<string> ClientApps,
    PolicyTargets Platforms,
    PolicyTargets Locations,
    IReadOnlyList<string> SignInRisk,
    IReadOnlyList<string> UserRisk,
    string DeviceFilter,
    IReadOnlyList<string> Grants,
    string GrantOperator,
    string AuthenticationStrength,
    SessionControls Session,
    DateTimeOffset? Created,
    DateTimeOffset? Modified)
{
    /// <summary>When it was last changed, or made when it never was.</summary>
    public DateTimeOffset? Changed => Modified ?? Created;

    /// <summary>A policy as Graph sends one.</summary>
    /// <param name="item">The policy's JSON.</param>
    /// <returns>The policy.</returns>
    public static ConditionalAccessPolicy Read(JsonElement item)
    {
        JsonElement conditions = JsonFields.Mapping(item, "conditions");
        JsonElement users = JsonFields.Mapping(conditions, "users");
        JsonElement apps = JsonFields.Mapping(conditions, "applications");
        JsonElement grant = JsonFields.Mapping(item, "grantControls");
        JsonElement filter = JsonFields.Mapping(JsonFields.Mapping(conditions, "devices"), "deviceFilter");
        string rule = JsonFields.Text(filter, "rule");
        return new ConditionalAccessPolicy(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "displayName"),
            StateOf(JsonFields.Text(item, "state")),
            PolicyTargets.Read(users, "includeUsers", "excludeUsers"),
            PolicyTargets.Read(users, "includeGroups", "excludeGroups"),
            PolicyTargets.Read(users, "includeRoles", "excludeRoles"),
            PolicyTargets.Read(apps, "includeApplications", "excludeApplications"),
            PolicyTargets.Strings(apps, "includeUserActions"),
            PolicyTargets.Strings(conditions, "clientAppTypes"),
            PolicyTargets.Read(JsonFields.Mapping(conditions, "platforms"), "includePlatforms", "excludePlatforms"),
            PolicyTargets.Read(JsonFields.Mapping(conditions, "locations"), "includeLocations", "excludeLocations"),
            PolicyTargets.Strings(conditions, "signInRiskLevels"),
            PolicyTargets.Strings(conditions, "userRiskLevels"),
            rule.Length > 0 ? $"{JsonFields.Text(filter, "mode")}: {rule}" : string.Empty,
            [.. PolicyTargets.Strings(grant, "builtInControls"), .. PolicyTargets.Strings(grant, "customAuthenticationFactors"), .. TermsOfUse(grant)],
            JsonFields.Text(grant, "operator"),
            JsonFields.Text(JsonFields.Mapping(grant, "authenticationStrength"), "displayName"),
            SessionControls.Read(JsonFields.Mapping(item, "sessionControls")),
            JsonFields.When(item, "createdDateTime"),
            JsonFields.When(item, "modifiedDateTime"));
    }

    // Graph names report-only enabledForReportingButNotEnforced; anything not known is taken as off,
    // the safer guess for a list that says what is enforced.
    private static PolicyState StateOf(string state) => state switch
    {
        "enabled" => PolicyState.On,
        "enabledForReportingButNotEnforced" => PolicyState.ReportOnly,
        _ => PolicyState.Off,
    };

    private static IEnumerable<string> TermsOfUse(JsonElement grant) =>
        PolicyTargets.Strings(grant, "termsOfUse").Count > 0 ? ["termsOfUse"] : [];
}
