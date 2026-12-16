using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.Demo.Pim;

/// <summary>The roles of the person signed in to the made-up tenant. Every name is invented.</summary>
public static class DemoPim
{
    /// <summary>Gives the roles, with the active ones ending a while after a given moment.</summary>
    /// <param name="now">The moment to count from.</param>
    /// <returns>Eight roles across the three areas, two of them active.</returns>
    public static IReadOnlyList<PimRole> Roles(DateTimeOffset now) =>
    [
        new(PimArea.Entra, "Security Administrator", "Directory", now.AddMinutes(102)),
        new(PimArea.Entra, "Security Reader", "Directory", null),
        new(PimArea.Entra, "Privileged Role Administrator", "Directory", null),
        new(PimArea.Azure, "Reader", "mg-contoso", now.AddMinutes(365)),
        new(PimArea.Azure, "Contributor", "sub-contoso-platform-prod", null),
        new(PimArea.Azure, "Key Vault Secrets Officer", "kv-contoso-prod-uks-01", null),
        new(PimArea.Groups, "Member", "sg-soc-analysts-tier2", null),
        new(PimArea.Groups, "Owner", "sg-break-glass-review", null),
    ];
}
