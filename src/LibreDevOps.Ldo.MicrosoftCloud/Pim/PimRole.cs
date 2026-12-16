namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>A role a person holds through Privileged Identity Management: one they can activate, or one that is active.</summary>
/// <param name="Area">Where the role is held.</param>
/// <param name="RoleName">The role's name, such as Security Reader.</param>
/// <param name="ScopeName">The name of what the role covers: the directory, a subscription, a group.</param>
/// <param name="ActiveUntil">When an active role ends, or null for a role that is only eligible.</param>
public sealed record PimRole(PimArea Area, string RoleName, string ScopeName, DateTimeOffset? ActiveUntil);
