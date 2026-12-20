using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step finding the secrets, certificates and keys ending soon.</summary>
public static partial class CloudTexts
{
    /// <summary>The label for how far ahead an expiry check looks.</summary>
    public static readonly TextEntry ExpiryStepWithinLabel = new("expiry.step.within.label", "expires within", kind: TextKind.Label);

    /// <summary>A number of days ahead.</summary>
    public static readonly TextEntry ExpiryStepDays = new("expiry.step.days", "{count} day", "{count} days");

    /// <summary>How far ahead an expiry check looks.</summary>
    public static readonly TextEntry ExpiryStepWithin = new("expiry.step.within", "{window}, or already expired");

    /// <summary>The label for what an expiry check reads in Entra.</summary>
    public static readonly TextEntry ExpiryStepAppsLabel = new("expiry.step.apps.label", "apps", kind: TextKind.Label);

    /// <summary>An expiry check reads the app registrations alone.</summary>
    public static readonly TextEntry ExpiryStepRegistrations = new("expiry.step.registrations", "app registration secrets and certificates");

    /// <summary>An expiry check reads the service principals too.</summary>
    public static readonly TextEntry ExpiryStepPrincipals = new("expiry.step.principals", "app registration and enterprise app secrets and certificates");

    /// <summary>The label for the vaults an expiry check reads.</summary>
    public static readonly TextEntry ExpiryStepVaultsLabel = new("expiry.step.vaults.label", "vaults", kind: TextKind.Label);

    /// <summary>The profile names no vaults.</summary>
    public static readonly TextEntry ExpiryStepNoVaults = new("expiry.step.vaults.none", "none configured in the profile");

    /// <summary>What an expiry check expects.</summary>
    public static readonly TextEntry ExpiryStepExpect = new("expiry.step.expect", "none (warning if any expired or expiring)");

    /// <summary>Nothing ended or ending.</summary>
    public static readonly TextEntry ExpiryStepNone = new("expiry.step.none", "Nothing expired or expiring within {window}.");

    /// <summary>One ended or ending.</summary>
    public static readonly TextEntry ExpiryStepFoundOne = new("expiry.step.found.one", "1 expired or expiring within {window}: {ended} expired, {ending} expiring.");

    /// <summary>Some ended or ending.</summary>
    public static readonly TextEntry ExpiryStepFoundMany = new("expiry.step.found.many", "{count} expired or expiring within {window}: {ended} expired, {ending} expiring.");

    /// <summary>The label for a vault that could not be read.</summary>
    public static readonly TextEntry ExpiryStepVaultFailedLabel = new("expiry.step.vault.failed.label", "read failed", kind: TextKind.Label);

    /// <summary>A vault that could not be read, and why.</summary>
    public static readonly TextEntry ExpiryStepVaultFailed = new("expiry.step.vault.failed", "{vault}: {problem}");

    /// <summary>How many vaults could not be read, in a summary.</summary>
    public static readonly TextEntry ExpiryStepVaults = new("expiry.step.vaults", "{count} key vault", "{count} key vaults");

    /// <summary>Nothing ended or ending in what was read, and some vaults could not be read.</summary>
    public static readonly TextEntry ExpiryStepPartNone = new("expiry.step.part.none", "Nothing expired or expiring within {window} in what was read. Couldn't read {vaults}.");

    /// <summary>One ended or ending, and some vaults could not be read.</summary>
    public static readonly TextEntry ExpiryStepPartOne = new("expiry.step.part.one", "1 expired or expiring within {window}: {ended} expired, {ending} expiring. Couldn't read {vaults}.");

    /// <summary>Some ended or ending, and some vaults could not be read.</summary>
    public static readonly TextEntry ExpiryStepPartMany = new("expiry.step.part.many", "{count} expired or expiring within {window}: {ended} expired, {ending} expiring. Couldn't read {vaults}.");
}
