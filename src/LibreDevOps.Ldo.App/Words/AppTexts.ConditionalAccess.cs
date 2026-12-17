using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Conditional Access page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry CaName = new("ca.name", "Conditional Access");

    /// <summary>The command it stands for.</summary>
    public static readonly TextEntry CaPrompt = new("ca.prompt", "$ ldo entra ca-policies", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry CaTitle = new("ca.title", "Conditional Access policies");

    /// <summary>What it does.</summary>
    public static readonly TextEntry CaIntro = new("ca.intro", "Read-only view of the tenant's Conditional Access policies: assignments, conditions, and grant and session controls. Policies modified in the last 7 days are highlighted.");

    /// <summary>The palette's entry.</summary>
    public static readonly TextEntry PaletteCa = new("palette.ca", "Load Conditional Access policies");

    /// <summary>The button.</summary>
    public static readonly TextEntry CaRead = new("ca.read", "Load policies");

    /// <summary>The filter's hint.</summary>
    public static readonly TextEntry CaFilterHint = new("ca.filter.hint", "Filter by name, state or grant control");

    /// <summary>Before anything is read.</summary>
    public static readonly TextEntry CaNotRead = new("ca.not.read", "Load policies to see the tenant's Conditional Access policies.");

    /// <summary>How many were read, and shown.</summary>
    public static readonly TextEntry CaCount = new("ca.count", "{count} policy: {on} on, {report} report-only, {off} off. {shown} shown.", "{count} policies: {on} on, {report} report-only, {off} off. {shown} shown.");

    /// <summary>The rail's mark: policies changed lately.</summary>
    public static readonly TextEntry CaMark = new("ca.mark", "{count} policy modified in the last 7 days", "{count} policies modified in the last 7 days");

    /// <summary>A state chip: every policy.</summary>
    public static readonly TextEntry CaStateAll = new("ca.state.all", "All");

    /// <summary>A policy that is on.</summary>
    public static readonly TextEntry CaStateOn = new("ca.state.on", "On");

    /// <summary>A policy in report-only.</summary>
    public static readonly TextEntry CaStateReport = new("ca.state.report", "Report-only");

    /// <summary>A policy that is off.</summary>
    public static readonly TextEntry CaStateOff = new("ca.state.off", "Off");

    /// <summary>A column: the policy.</summary>
    public static readonly TextEntry CaColumnPolicy = new("ca.column.policy", "Policy", kind: TextKind.Label);

    /// <summary>A column: its state.</summary>
    public static readonly TextEntry CaColumnState = new("ca.column.state", "State", kind: TextKind.Label);

    /// <summary>A column: when it was changed.</summary>
    public static readonly TextEntry CaColumnChanged = new("ca.column.changed", "Modified", kind: TextKind.Label);

    /// <summary>Some taken in, and some left out.</summary>
    public static readonly TextEntry CaExcluded = new("ca.excluded", "{targets}, {count} excluded");

    /// <summary>Users by number.</summary>
    public static readonly TextEntry CaUsers = new("ca.users", "{count} user", "{count} users");

    /// <summary>Groups by number.</summary>
    public static readonly TextEntry CaGroups = new("ca.groups", "{count} group", "{count} groups");

    /// <summary>Roles by number.</summary>
    public static readonly TextEntry CaRoles = new("ca.roles", "{count} role", "{count} roles");

    /// <summary>Apps by number.</summary>
    public static readonly TextEntry CaApps = new("ca.apps", "{count} app", "{count} apps");

    /// <summary>Nothing.</summary>
    public static readonly TextEntry CaNone = new("ca.none", "none");

    /// <summary>Every user.</summary>
    public static readonly TextEntry CaAllUsers = new("ca.all.users", "All users");

    /// <summary>Guests and external users.</summary>
    public static readonly TextEntry CaGuests = new("ca.guests", "Guest or external users");

    /// <summary>Every app.</summary>
    public static readonly TextEntry CaAllApps = new("ca.all.apps", "All resources");

    /// <summary>Office 365's apps.</summary>
    public static readonly TextEntry CaOffice = new("ca.office", "Office 365");

    /// <summary>Microsoft's admin portals.</summary>
    public static readonly TextEntry CaAdminPortals = new("ca.admin.portals", "Microsoft admin portals");

    /// <summary>The user action of registering security information.</summary>
    public static readonly TextEntry CaRegisterSecurity = new("ca.register.security", "Register security information");

    /// <summary>The user action of registering or joining a device.</summary>
    public static readonly TextEntry CaRegisterDevice = new("ca.register.device", "Register or join devices");

    /// <summary>Any location.</summary>
    public static readonly TextEntry CaAnyLocation = new("ca.any.location", "Any network or location");

    /// <summary>Every trusted location.</summary>
    public static readonly TextEntry CaTrustedLocations = new("ca.trusted.locations", "All trusted networks and locations");

    /// <summary>Any platform, or any client.</summary>
    public static readonly TextEntry CaAny = new("ca.any", "any");

    /// <summary>A grant: block.</summary>
    public static readonly TextEntry CaBlock = new("ca.block", "Block access");

    /// <summary>A grant: MFA.</summary>
    public static readonly TextEntry CaMfa = new("ca.mfa", "MFA");

    /// <summary>A grant: a compliant device.</summary>
    public static readonly TextEntry CaCompliantDevice = new("ca.compliant.device", "compliant device");

    /// <summary>A grant: a hybrid joined device.</summary>
    public static readonly TextEntry CaHybridDevice = new("ca.hybrid.device", "hybrid joined device");

    /// <summary>A grant: an approved client app.</summary>
    public static readonly TextEntry CaApprovedApp = new("ca.approved.app", "approved client app");

    /// <summary>A grant: an app protection policy.</summary>
    public static readonly TextEntry CaProtectedApp = new("ca.protected.app", "app protection policy");

    /// <summary>A grant: a password change.</summary>
    public static readonly TextEntry CaPasswordChange = new("ca.password.change", "password change");

    /// <summary>A grant: terms of use.</summary>
    public static readonly TextEntry CaTermsOfUse = new("ca.terms.of.use", "terms of use");

    /// <summary>Grants joined: one of them needed.</summary>
    public static readonly TextEntry CaOr = new("ca.or", "or");

    /// <summary>Grants joined: all of them needed.</summary>
    public static readonly TextEntry CaAnd = new("ca.and", "and");

    /// <summary>An authentication strength required.</summary>
    public static readonly TextEntry CaStrength = new("ca.strength", "authentication strength: {name}");

    /// <summary>A session control: sign in again after hours.</summary>
    public static readonly TextEntry CaEveryHours = new("ca.every.hours", "sign-in frequency: {count} hour", "sign-in frequency: {count} hours");

    /// <summary>A session control: sign in again after days.</summary>
    public static readonly TextEntry CaEveryDays = new("ca.every.days", "sign-in frequency: {count} day", "sign-in frequency: {count} days");

    /// <summary>A session control: sign in every time.</summary>
    public static readonly TextEntry CaEveryTime = new("ca.every.time", "sign-in frequency: every time");

    /// <summary>A session control: whether the browser stays signed in.</summary>
    public static readonly TextEntry CaBrowser = new("ca.browser", "persistent browser session: {mode}");

    /// <summary>A session control: the app's own restrictions.</summary>
    public static readonly TextEntry CaAppEnforced = new("ca.app.enforced", "app-enforced restrictions");

    /// <summary>A session control: Defender for Cloud Apps.</summary>
    public static readonly TextEntry CaCloudApps = new("ca.cloud.apps", "Defender for Cloud Apps: {control}");

    /// <summary>A session control: resilience defaults off.</summary>
    public static readonly TextEntry CaResilienceOff = new("ca.resilience.off", "resilience defaults disabled");

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactState = new("ca.fact.state", "state", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactUsers = new("ca.fact.users", "users", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactUsersOut = new("ca.fact.users.out", "users excluded", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactGroups = new("ca.fact.groups", "groups", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactGroupsOut = new("ca.fact.groups.out", "groups excluded", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactRoles = new("ca.fact.roles", "roles", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactRolesOut = new("ca.fact.roles.out", "roles excluded", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactApps = new("ca.fact.apps", "apps", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactAppsOut = new("ca.fact.apps.out", "apps excluded", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactActions = new("ca.fact.actions", "user actions", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactClients = new("ca.fact.clients", "client apps", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactPlatforms = new("ca.fact.platforms", "platforms", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactPlatformsOut = new("ca.fact.platforms.out", "platforms excluded", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactLocations = new("ca.fact.locations", "locations", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactLocationsOut = new("ca.fact.locations.out", "locations excluded", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactSignInRisk = new("ca.fact.sign.in.risk", "sign-in risk", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactUserRisk = new("ca.fact.user.risk", "user risk", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactDevices = new("ca.fact.devices", "device filter", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactGrant = new("ca.fact.grant", "grant", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactSession = new("ca.fact.session", "session", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactCreated = new("ca.fact.created", "created", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactChanged = new("ca.fact.changed", "modified", kind: TextKind.Label);

    /// <summary>A fact's label.</summary>
    public static readonly TextEntry CaFactId = new("ca.fact.id", "id", kind: TextKind.Label);

    /// <summary>While names are read.</summary>
    public static readonly TextEntry CaNaming = new("ca.naming", "Resolving names...");

    /// <summary>Names that could not be read.</summary>
    public static readonly TextEntry CaNamesUnread = new("ca.names.unread", "Couldn't resolve names for {kinds}, so IDs are shown. Required permissions: Directory.Read.All (users and groups), RoleManagement.Read.Directory (roles), Application.Read.All (apps), Policy.Read.All (named locations).");

    /// <summary>A kind of name: users and groups.</summary>
    public static readonly TextEntry CaKindPeople = new("ca.kind.people", "users and groups");

    /// <summary>A kind of name: roles.</summary>
    public static readonly TextEntry CaKindRoles = new("ca.kind.roles", "roles");

    /// <summary>A kind of name: apps.</summary>
    public static readonly TextEntry CaKindApps = new("ca.kind.apps", "apps");

    /// <summary>A kind of name: named locations.</summary>
    public static readonly TextEntry CaKindLocations = new("ca.kind.locations", "named locations");

    /// <summary>Copying the policy's id.</summary>
    public static readonly TextEntry CaCopyId = new("ca.copy.id", "Copy ID");

    /// <summary>The id was copied.</summary>
    public static readonly TextEntry CaIdCopied = new("ca.id.copied", "Policy ID copied.");
}
