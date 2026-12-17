using System.Globalization;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;

namespace LibreDevOps.Ldo.App.Users;

/// <summary>A group a user is in, as the page shows it.</summary>
/// <param name="Name">The group's name.</param>
/// <param name="Id">Its object id.</param>
/// <param name="Membership">Directly, or through another group.</param>
/// <param name="Kind">Dynamic or assigned, security or not.</param>
public sealed record UserGroupRow(string Name, string Id, string Membership, string Kind)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>The row for a group.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The row.</returns>
    public static UserGroupRow From(UserGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);
        string[] kind =
        [
            (group.IsDynamic ? AppTexts.UsersDynamic : AppTexts.UsersAssigned).Format(),
            .. group.IsSecurity is { } security ? [(security ? AppTexts.UsersSecurity : AppTexts.UsersNotSecurity).Format()] : Array.Empty<string>(),
        ];
        return new UserGroupRow(group.Name, group.Id, (group.IsDirect ? AppTexts.UsersDirect : AppTexts.UsersNested).Format(), string.Join(", ", kind));
    }
}

/// <summary>A directory role a user holds or can activate, as the page shows it.</summary>
/// <param name="Name">The role's name.</param>
/// <param name="State">Active or eligible.</param>
/// <param name="IsActive">Whether it is held now.</param>
/// <param name="Scope">Where it applies.</param>
/// <param name="Ends">When it ends, in the computer's time, or permanent.</param>
public sealed record UserRoleRow(string Name, string State, bool IsActive, string Scope, string Ends)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenRole.Format(new TextValue("role", Name), new TextValue("scope", Scope));

    /// <summary>The row for a role.</summary>
    /// <param name="role">The role.</param>
    /// <param name="zone">The computer's time zone.</param>
    /// <returns>The row.</returns>
    public static UserRoleRow From(UserRole role, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(role);
        bool active = role.State == UserRoleState.Active;
        return new UserRoleRow(
            role.Name,
            (active ? AppTexts.UsersActive : AppTexts.UsersEligible).Format(),
            active,
            role.Scope is "/" or "" ? AppTexts.UsersWholeTenant.Format() : role.Scope,
            role.Ends is { } ends ? SignInRow.Shown(ends, zone) : AppTexts.UsersPermanent.Format());
    }
}

/// <summary>A sign-in, as the page shows it.</summary>
/// <param name="When">When, in the computer's time.</param>
/// <param name="App">The app signed in to.</param>
/// <param name="Result">Success, or the error and why.</param>
/// <param name="IsFailure">Whether it failed.</param>
/// <param name="Address">The address it came from, and where that is.</param>
/// <param name="Device">The device and its operating system, when known.</param>
/// <param name="ConditionalAccess">What Conditional Access made of it.</param>
public sealed record SignInRow(string When, string App, string Result, bool IsFailure, string Address, string Device, string ConditionalAccess)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenSignIn.Format(new TextValue("when", When), new TextValue("app", App), new TextValue("result", Result));

    /// <summary>The row for a sign-in.</summary>
    /// <param name="signIn">The sign-in.</param>
    /// <param name="zone">The computer's time zone.</param>
    /// <returns>The row.</returns>
    public static SignInRow From(SignInEvent signIn, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(signIn);
        string[] address = [signIn.IpAddress, signIn.Location.Length > 0 ? $"({signIn.Location})" : string.Empty];
        string[] device = [signIn.Device, signIn.OperatingSystem.Length > 0 ? $"({signIn.OperatingSystem})" : string.Empty];
        return new SignInRow(
            signIn.When is { } when ? Shown(when, zone) : string.Empty,
            signIn.App,
            signIn.Succeeded
                ? AppTexts.UsersSucceeded.Format()
                : AppTexts.UsersFailed.Format(new TextValue("code", signIn.ErrorCode), new TextValue("reason", signIn.FailureReason)).TrimEnd(' ', ':'),
            !signIn.Succeeded,
            string.Join(' ', address.Where(part => part.Length > 0)),
            string.Join(' ', device.Where(part => part.Length > 0)),
            signIn.ConditionalAccess);
    }

    /// <summary>A time in the computer's zone, to the minute.</summary>
    /// <param name="time">The time.</param>
    /// <param name="zone">The zone.</param>
    /// <returns>It, written.</returns>
    internal static string Shown(DateTimeOffset time, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(time, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
