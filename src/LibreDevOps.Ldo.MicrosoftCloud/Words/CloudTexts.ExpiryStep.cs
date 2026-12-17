using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step finding the secrets, certificates and keys ending soon.</summary>
public static partial class CloudTexts
{
    /// <summary>The label for how far ahead an expiry check looks.</summary>
    public static readonly TextEntry ExpiryStepWithinLabel = new("expiry.step.within.label", "ends within", kind: TextKind.Label);

    /// <summary>A number of days ahead.</summary>
    public static readonly TextEntry ExpiryStepDays = new("expiry.step.days", "{count} day", "{count} days");

    /// <summary>How far ahead an expiry check looks.</summary>
    public static readonly TextEntry ExpiryStepWithin = new("expiry.step.within", "{window}, or has ended");

    /// <summary>The label for what an expiry check reads in Entra.</summary>
    public static readonly TextEntry ExpiryStepAppsLabel = new("expiry.step.apps.label", "apps", kind: TextKind.Label);

    /// <summary>An expiry check reads the app registrations alone.</summary>
    public static readonly TextEntry ExpiryStepRegistrations = new("expiry.step.registrations", "the app registrations' secrets and certificates");

    /// <summary>An expiry check reads the service principals too.</summary>
    public static readonly TextEntry ExpiryStepPrincipals = new("expiry.step.principals", "the app registrations' and the enterprise apps' secrets and certificates");

    /// <summary>The label for the vaults an expiry check reads.</summary>
    public static readonly TextEntry ExpiryStepVaultsLabel = new("expiry.step.vaults.label", "vaults", kind: TextKind.Label);

    /// <summary>The profile names no vaults.</summary>
    public static readonly TextEntry ExpiryStepNoVaults = new("expiry.step.vaults.none", "none: the profile names none");

    /// <summary>What an expiry check expects.</summary>
    public static readonly TextEntry ExpiryStepExpect = new("expiry.step.expect", "none: anything ended or ending needs a look");

    /// <summary>Nothing ended or ending.</summary>
    public static readonly TextEntry ExpiryStepNone = new("expiry.step.none", "Nothing ends within {window}, and nothing has ended.");

    /// <summary>One ended or ending.</summary>
    public static readonly TextEntry ExpiryStepFoundOne = new("expiry.step.found.one", "1 has ended or ends within {window}: {ended} ended, {ending} ending.");

    /// <summary>Some ended or ending.</summary>
    public static readonly TextEntry ExpiryStepFoundMany = new("expiry.step.found.many", "{count} have ended or end within {window}: {ended} ended, {ending} ending.");

    /// <summary>The label for a vault that could not be read.</summary>
    public static readonly TextEntry ExpiryStepVaultFailedLabel = new("expiry.step.vault.failed.label", "not read", kind: TextKind.Label);

    /// <summary>A vault that could not be read, and why.</summary>
    public static readonly TextEntry ExpiryStepVaultFailed = new("expiry.step.vault.failed", "{vault}: {problem}");
}
