namespace LibreDevOps.Ldo.App.Pim;

/// <summary>Which roles the PIM page lists.</summary>
public enum PimTab
{
    /// <summary>The roles the person can activate.</summary>
    Eligible,

    /// <summary>The roles the person holds now, activated or assigned outright.</summary>
    Active,

    /// <summary>The person's requests still waiting for approval.</summary>
    Pending,
}
