using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>A user in Entra ID.</summary>
/// <param name="Id">Their object id.</param>
/// <param name="Name">Their display name.</param>
/// <param name="PrincipalName">Their user principal name.</param>
/// <param name="Mail">Their mail address, or empty.</param>
/// <param name="Enabled">Whether they can sign in, or null when Graph did not say.</param>
/// <param name="UserType">Member or Guest.</param>
/// <param name="Synced">Whether they come from an on-premises directory, or null when not.</param>
public sealed record EntraUser(string Id, string Name, string PrincipalName, string Mail, bool? Enabled, string UserType, bool? Synced)
{
    /// <summary>The fields read.</summary>
    internal const string Select = "id,displayName,userPrincipalName,mail,accountEnabled,userType,onPremisesSyncEnabled";

    /// <summary>A user as Graph sends one.</summary>
    /// <param name="item">The user's JSON.</param>
    /// <returns>The user.</returns>
    public static EntraUser Read(JsonElement item) =>
        new(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "displayName"),
            JsonFields.Text(item, "userPrincipalName"),
            JsonFields.Text(item, "mail"),
            JsonFields.Flag(item, "accountEnabled"),
            JsonFields.Text(item, "userType"),
            JsonFields.Flag(item, "onPremisesSyncEnabled"));
}

/// <summary>A group a user is in.</summary>
/// <param name="Id">Its object id.</param>
/// <param name="Name">Its display name.</param>
/// <param name="IsDynamic">Whether its members come from a rule.</param>
/// <param name="IsSecurity">Whether it is a security group, or null when Graph did not say.</param>
/// <param name="IsDirect">Whether the user is a member of it themselves, not only through another group.</param>
public sealed record UserGroup(string Id, string Name, bool IsDynamic, bool? IsSecurity, bool IsDirect);

/// <summary>Whether a role is held now or can be activated.</summary>
public enum UserRoleState
{
    /// <summary>Held now.</summary>
    Active,

    /// <summary>PIM makes the user eligible to activate it.</summary>
    Eligible,
}

/// <summary>A directory role a user holds, or is eligible for.</summary>
/// <param name="Name">The role's name.</param>
/// <param name="TemplateId">The role's template id.</param>
/// <param name="State">Held now, or eligible.</param>
/// <param name="Scope">Where it applies: / for the whole tenant.</param>
/// <param name="Ends">When it ends, or null when it does not.</param>
public sealed record UserRole(string Name, string TemplateId, UserRoleState State, string Scope, DateTimeOffset? Ends);

/// <summary>The groups a user is in, and the directory roles they hold now, nested ones included.</summary>
/// <param name="Groups">Their groups, by name.</param>
/// <param name="ActiveRoles">The roles they hold now, by name.</param>
public sealed record UserMemberships(IReadOnlyList<UserGroup> Groups, IReadOnlyList<UserRole> ActiveRoles);

/// <summary>One sign-in to Entra ID. An error code of 0 is a success.</summary>
/// <param name="Id">The sign-in's id.</param>
/// <param name="When">When it happened.</param>
/// <param name="User">The user principal name.</param>
/// <param name="App">The app signed in to.</param>
/// <param name="IpAddress">Where from.</param>
/// <param name="ClientApp">The client used.</param>
/// <param name="ConditionalAccess">What Conditional Access made of it: success, failure or notApplied.</param>
/// <param name="ErrorCode">0 for a success, else Entra's error code.</param>
/// <param name="FailureReason">Why it failed, or empty.</param>
/// <param name="Device">The device's name, when Entra knows it.</param>
/// <param name="OperatingSystem">The device's operating system.</param>
/// <param name="Location">The city and country it came from.</param>
public sealed record SignInEvent(
    string Id,
    DateTimeOffset? When,
    string User,
    string App,
    string IpAddress,
    string ClientApp,
    string ConditionalAccess,
    int ErrorCode,
    string FailureReason,
    string Device,
    string OperatingSystem,
    string Location)
{
    /// <summary>Whether it succeeded.</summary>
    public bool Succeeded => ErrorCode == 0;

    /// <summary>A sign-in as Graph sends one.</summary>
    /// <param name="item">The sign-in's JSON.</param>
    /// <returns>The sign-in.</returns>
    public static SignInEvent Read(JsonElement item)
    {
        JsonElement status = JsonFields.Mapping(item, "status");
        JsonElement device = JsonFields.Mapping(item, "deviceDetail");
        JsonElement location = JsonFields.Mapping(item, "location");
        double? code = JsonFields.Number(status, "errorCode");
        string[] place = [JsonFields.Text(location, "city"), JsonFields.Text(location, "countryOrRegion")];
        return new SignInEvent(
            JsonFields.Text(item, "id"),
            JsonFields.When(item, "createdDateTime"),
            JsonFields.Text(item, "userPrincipalName"),
            JsonFields.Text(item, "appDisplayName"),
            JsonFields.Text(item, "ipAddress"),
            JsonFields.Text(item, "clientAppUsed"),
            JsonFields.Text(item, "conditionalAccessStatus"),
            code is { } number && number == Math.Floor(number) && Math.Abs(number) < int.MaxValue ? (int)number : 0,
            JsonFields.Text(status, "failureReason"),
            JsonFields.Text(device, "displayName"),
            JsonFields.Text(device, "operatingSystem"),
            string.Join(", ", place.Where(part => part.Length > 0)));
    }
}
