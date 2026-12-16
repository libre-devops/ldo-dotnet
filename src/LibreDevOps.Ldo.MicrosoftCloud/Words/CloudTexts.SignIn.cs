using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>Microsoft's services' sentences. This part: clouds and signing in.</summary>
public static partial class CloudTexts
{
    /// <summary>A cloud name the app does not know.</summary>
    public static readonly TextEntry CloudUnknown = new("cloud.unknown", "'{name}' is not a cloud the app knows.");

    /// <summary>What to do about an unknown cloud.</summary>
    public static readonly TextEntry CloudUnknownHint = new("cloud.unknown.hint", "Use one of public, usgov or china.");

    /// <summary>The Azure CLI cannot be found.</summary>
    public static readonly TextEntry SignInCliMissing = new("sign.in.cli.missing", "The Azure CLI is not installed, or not on the PATH.");

    /// <summary>What to do when the Azure CLI cannot be found.</summary>
    public static readonly TextEntry SignInCliMissingHint = new("sign.in.cli.missing.hint", "Install it from https://learn.microsoft.com/cli/azure/install-azure-cli, or use a profile that signs in in a browser.");

    /// <summary>The Azure CLI's sign-in has lapsed.</summary>
    public static readonly TextEntry SignInCliLapsed = new("sign.in.cli.lapsed", "The Azure CLI's sign-in to tenant {tenant} has lapsed: {reason}.");

    /// <summary>What to do about a lapsed Azure CLI sign-in.</summary>
    public static readonly TextEntry SignInCliLapsedHint = new("sign.in.cli.lapsed.hint", "Run az login --tenant {tenant}, then check again.");

    /// <summary>The Azure CLI did not answer in time.</summary>
    public static readonly TextEntry SignInCliTimeout = new("sign.in.cli.timeout", "The Azure CLI did not answer within {seconds} seconds.");

    /// <summary>What to do when the Azure CLI is slow.</summary>
    public static readonly TextEntry SignInCliTimeoutHint = new("sign.in.cli.timeout.hint", "Try again. If it goes on, run az account show to see what it says.");

    /// <summary>The Azure CLI failed for another reason.</summary>
    public static readonly TextEntry SignInCliFailed = new("sign.in.cli.failed", "The Azure CLI could not get a token for tenant {tenant} ({code}).");

    /// <summary>A profile that signs in with the Azure CLI cannot sign in from the app.</summary>
    public static readonly TextEntry SignInCliNotHere = new("sign.in.cli.not.here", "Profile {name} signs in with the Azure CLI: run az login --tenant {tenant} yourself, then check again.");

    /// <summary>A person has to sign in in a browser.</summary>
    public static readonly TextEntry SignInNeeded = new("sign.in.needed", "Sign in to tenant {tenant} to go on.");

    /// <summary>A kept browser sign-in has lapsed.</summary>
    public static readonly TextEntry SignInLapsed = new("sign.in.lapsed", "The sign-in to tenant {tenant} has lapsed: {reason}. Sign in again to go on.");

    /// <summary>Entra ID refused a browser sign-in.</summary>
    public static readonly TextEntry SignInRefused = new("sign.in.refused", "The sign-in to tenant {tenant} was refused ({code}).");

    /// <summary>A browser sign-in took too long.</summary>
    public static readonly TextEntry SignInTimeout = new("sign.in.timeout", "The sign-in was not finished within {minutes} minutes.");

    /// <summary>What to do about a sign-in that took too long.</summary>
    public static readonly TextEntry SignInTimeoutHint = new("sign.in.timeout.hint", "Start it again, and finish it in the browser window that opens.");

    /// <summary>A browser profile with no app.</summary>
    public static readonly TextEntry SignInNoClient = new("sign.in.no.client", "Profile {name} signs in in a browser, but names no app to sign in through.");

    /// <summary>What to do about a browser profile with no app.</summary>
    public static readonly TextEntry SignInNoClientHint = new("sign.in.no.client.hint", "Give it the client id of an app registered in the tenant.");

    /// <summary>A profile name that cannot name a file.</summary>
    public static readonly TextEntry SignInBadName = new("sign.in.bad.name", "'{name}' cannot be a profile's name: use letters, digits, dots, hyphens and underscores.");

    /// <summary>Hint: the app needs consent.</summary>
    public static readonly TextEntry SignInHintConsent = new("sign.in.hint.consent", "The app needs consent for its permissions: an administrator can grant it in Entra ID.");

    /// <summary>Hint: no such app in the tenant.</summary>
    public static readonly TextEntry SignInHintNoApp = new("sign.in.hint.no.app", "No app with this client id exists in the tenant: check the profile's client id.");

    /// <summary>Hint: the app must allow public client flows.</summary>
    public static readonly TextEntry SignInHintPublicClient = new("sign.in.hint.public.client", "The app must allow public client flows (Authentication, Allow public client flows).");

    /// <summary>Hint: the app needs the localhost redirect address.</summary>
    public static readonly TextEntry SignInHintRedirect = new("sign.in.hint.redirect", "Add http://localhost as a Mobile and desktop redirect address on the app.");

    /// <summary>Why a sign-in lapsed: unused too long.</summary>
    public static readonly TextEntry LapseUnused = new("lapse.unused", "the session went unused for too long, so its refresh token expired");

    /// <summary>Why a sign-in lapsed: a sign-in frequency policy.</summary>
    public static readonly TextEntry LapseFrequency = new("lapse.frequency", "a Conditional Access sign-in frequency policy wants a fresh sign-in");

    /// <summary>Why a sign-in lapsed: revoked.</summary>
    public static readonly TextEntry LapseRevoked = new("lapse.revoked", "the session was revoked (by an administrator, or by signing out everywhere)");

    /// <summary>Why a sign-in lapsed: a password change.</summary>
    public static readonly TextEntry LapsePasswordChanged = new("lapse.password.changed", "a password change or expiry ended the session");

    /// <summary>Why a sign-in lapsed: the password expired.</summary>
    public static readonly TextEntry LapsePasswordExpired = new("lapse.password.expired", "the password has expired");

    /// <summary>Why a sign-in lapsed: MFA is now required.</summary>
    public static readonly TextEntry LapseMfaRequired = new("lapse.mfa.required", "multi-factor authentication is now required");

    /// <summary>Why a sign-in lapsed: the session's MFA expired.</summary>
    public static readonly TextEntry LapseMfaExpired = new("lapse.mfa.expired", "the multi-factor authentication on the session has expired");

    /// <summary>Why a sign-in lapsed: MFA must be set up.</summary>
    public static readonly TextEntry LapseMfaSetup = new("lapse.mfa.setup", "multi-factor authentication must be set up for this account");

    /// <summary>Why a sign-in lapsed: an external challenge.</summary>
    public static readonly TextEntry LapseExternal = new("lapse.external", "an external security challenge was not satisfied");

    /// <summary>Why a sign-in lapsed: the Azure CLI has none for the tenant.</summary>
    public static readonly TextEntry LapseNoSignIn = new("lapse.no.sign.in", "the Azure CLI has no usable sign-in for this tenant");

    /// <summary>Why a sign-in lapsed: it expired.</summary>
    public static readonly TextEntry LapseExpired = new("lapse.expired", "the sign-in expired");

    /// <summary>A runbook step's label for the profile it signs in with.</summary>
    public static readonly TextEntry StepProfile = new("step.profile", "profile", kind: TextKind.Label);

    /// <summary>A runbook step's label for the tenant.</summary>
    public static readonly TextEntry StepTenant = new("step.tenant", "tenant", kind: TextKind.Label);

    /// <summary>A runbook step's label for who is signed in.</summary>
    public static readonly TextEntry StepAccount = new("step.account", "account", kind: TextKind.Label);

    /// <summary>What the sign-in step gives.</summary>
    public static readonly TextEntry StepSignedIn = new("step.signed.in", "Signed in as {account}.");

    /// <summary>The sign-in step, when the sign-in is not ready.</summary>
    public static readonly TextEntry StepSignInNotReady = new("step.sign.in.not.ready", "The sign-in is not ready: {problem}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepSignInNotReadyHint = new("step.sign.in.not.ready.hint", "Sign in from the header, then run again from this step.");
}
