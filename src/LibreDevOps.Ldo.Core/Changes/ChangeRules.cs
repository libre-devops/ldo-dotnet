namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>The fixed limits every change follows.</summary>
public static class ChangeRules
{
    /// <summary>The most changes one go makes: a slip in a list is caught before it is a hundred things changed.</summary>
    public const int MaxChanges = 20;

    /// <summary>How long a plan can be trusted: after this, what it read may have changed.</summary>
    public static readonly TimeSpan PlanGoesStaleAfter = TimeSpan.FromMinutes(5);
}
