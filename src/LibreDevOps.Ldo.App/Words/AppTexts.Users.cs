using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Users page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry UsersName = new("users.name", "Users");

    /// <summary>The command it stands for.</summary>
    public static readonly TextEntry UsersPrompt = new("users.prompt", "$ ldo entra user-groups", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry UsersTitle = new("users.title", "Users in Entra ID");

    /// <summary>What it does.</summary>
    public static readonly TextEntry UsersIntro = new("users.intro", "Look someone up to see their account, the groups they are in, the directory roles they hold or can activate, and their recent sign-ins. It only reads.");

    /// <summary>The palette's entry.</summary>
    public static readonly TextEntry PaletteUsers = new("palette.users", "Look up a user in Entra ID");

    /// <summary>The box's hint.</summary>
    public static readonly TextEntry UsersQueryHint = new("users.query.hint", "User principal name, object id or display name");

    /// <summary>The button.</summary>
    public static readonly TextEntry UsersLookUp = new("users.look.up", "Look up");

    /// <summary>Before anyone is looked up.</summary>
    public static readonly TextEntry UsersNotRead = new("users.not.read", "Look someone up by their user principal name, object id or display name.");

    /// <summary>Who was found.</summary>
    public static readonly TextEntry UsersFound = new("users.found", "{name}, {principal}");

    /// <summary>A fact's label: the object id.</summary>
    public static readonly TextEntry UsersObjectId = new("users.object.id", "object id", kind: TextKind.Label);

    /// <summary>A fact's label: whether they can sign in.</summary>
    public static readonly TextEntry UsersAccount = new("users.account", "account", kind: TextKind.Label);

    /// <summary>A fact's label: member or guest.</summary>
    public static readonly TextEntry UsersType = new("users.type", "type", kind: TextKind.Label);

    /// <summary>A fact's label: where the account comes from.</summary>
    public static readonly TextEntry UsersSource = new("users.source", "comes from", kind: TextKind.Label);

    /// <summary>A fact's label: mail.</summary>
    public static readonly TextEntry UsersMail = new("users.mail", "mail", kind: TextKind.Label);

    /// <summary>An account that can sign in.</summary>
    public static readonly TextEntry UsersEnabled = new("users.enabled", "enabled");

    /// <summary>An account that cannot.</summary>
    public static readonly TextEntry UsersDisabled = new("users.disabled", "disabled: cannot sign in");

    /// <summary>Not said.</summary>
    public static readonly TextEntry UsersUnknown = new("users.unknown", "not known");

    /// <summary>An account synced from Active Directory.</summary>
    public static readonly TextEntry UsersSynced = new("users.synced", "on-premises Active Directory");

    /// <summary>An account made in the cloud.</summary>
    public static readonly TextEntry UsersCloud = new("users.cloud", "Entra ID (cloud only)");

    /// <summary>The groups' heading.</summary>
    public static readonly TextEntry UsersGroups = new("users.groups", "Groups");

    /// <summary>How many groups.</summary>
    public static readonly TextEntry UsersGroupsCount = new("users.groups.count", "{count} group, {direct} directly", "{count} groups, {direct} directly");

    /// <summary>The group column.</summary>
    public static readonly TextEntry UsersGroup = new("users.group", "Group");

    /// <summary>The membership column.</summary>
    public static readonly TextEntry UsersMembership = new("users.membership", "Member");

    /// <summary>The kind column.</summary>
    public static readonly TextEntry UsersGroupKind = new("users.group.kind", "Kind");

    /// <summary>A direct member.</summary>
    public static readonly TextEntry UsersDirect = new("users.direct", "directly");

    /// <summary>A member through another group.</summary>
    public static readonly TextEntry UsersNested = new("users.nested", "through a group");

    /// <summary>A group whose members come from a rule.</summary>
    public static readonly TextEntry UsersDynamic = new("users.dynamic", "dynamic");

    /// <summary>A group whose members are added.</summary>
    public static readonly TextEntry UsersAssigned = new("users.assigned", "assigned");

    /// <summary>A security group.</summary>
    public static readonly TextEntry UsersSecurity = new("users.security", "security");

    /// <summary>A Microsoft 365 or distribution group.</summary>
    public static readonly TextEntry UsersNotSecurity = new("users.not.security", "not security");

    /// <summary>The roles' heading.</summary>
    public static readonly TextEntry UsersRoles = new("users.roles", "Directory roles");

    /// <summary>How many roles.</summary>
    public static readonly TextEntry UsersRolesCount = new("users.roles.count", "{active} held now, {eligible} eligible through PIM");

    /// <summary>No roles at all.</summary>
    public static readonly TextEntry UsersNoRoles = new("users.no.roles", "No directory role held now, and none eligible.");

    /// <summary>The role column.</summary>
    public static readonly TextEntry UsersRole = new("users.role", "Role");

    /// <summary>The state column.</summary>
    public static readonly TextEntry UsersState = new("users.state", "State");

    /// <summary>The scope column.</summary>
    public static readonly TextEntry UsersScope = new("users.scope", "Scope");

    /// <summary>The ends column.</summary>
    public static readonly TextEntry UsersEnds = new("users.ends", "Ends");

    /// <summary>A role held now.</summary>
    public static readonly TextEntry UsersActive = new("users.active", "active");

    /// <summary>A role that can be activated.</summary>
    public static readonly TextEntry UsersEligible = new("users.eligible", "eligible");

    /// <summary>The whole tenant.</summary>
    public static readonly TextEntry UsersWholeTenant = new("users.whole.tenant", "whole tenant");

    /// <summary>No end.</summary>
    public static readonly TextEntry UsersPermanent = new("users.permanent", "permanent");

    /// <summary>Eligibility that could not be read.</summary>
    public static readonly TextEntry UsersEligibleUnread = new("users.eligible.unread", "The roles PIM makes them eligible for could not be read: {problem}");

    /// <summary>The sign-ins' heading.</summary>
    public static readonly TextEntry UsersSignIns = new("users.sign.ins", "Sign-ins");

    /// <summary>How many sign-ins.</summary>
    public static readonly TextEntry UsersSignInsCount = new("users.sign.ins.count", "{count} sign-in in the last {window}, {failed} failed", "{count} sign-ins in the last {window}, {failed} failed");

    /// <summary>A full page of sign-ins.</summary>
    public static readonly TextEntry UsersSignInsMost = new("users.sign.ins.most", "The newest {count} sign-ins in the last {window}, {failed} failed: there may be more.");

    /// <summary>Only failures.</summary>
    public static readonly TextEntry UsersFailuresOnly = new("users.failures.only", "Failures only");

    /// <summary>The window's label.</summary>
    public static readonly TextEntry UsersWindow = new("users.window", "Looking back", kind: TextKind.Label);

    /// <summary>The when column.</summary>
    public static readonly TextEntry UsersWhen = new("users.when", "When");

    /// <summary>The app column.</summary>
    public static readonly TextEntry UsersApp = new("users.app", "App");

    /// <summary>The result column.</summary>
    public static readonly TextEntry UsersResult = new("users.result", "Result");

    /// <summary>The address column.</summary>
    public static readonly TextEntry UsersAddress = new("users.address", "From");

    /// <summary>The device column.</summary>
    public static readonly TextEntry UsersDevice = new("users.device", "Device");

    /// <summary>The Conditional Access column.</summary>
    public static readonly TextEntry UsersConditionalAccess = new("users.conditional.access", "Conditional Access");

    /// <summary>A sign-in that worked.</summary>
    public static readonly TextEntry UsersSucceeded = new("users.succeeded", "success");

    /// <summary>A sign-in that failed.</summary>
    public static readonly TextEntry UsersFailed = new("users.failed", "{code}: {reason}");
}
