using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>Microsoft's services' sentences. This part: clouds and signing in.</summary>
public static partial class CloudTexts
{
    /// <summary>A cloud name the app does not know.</summary>
    public static readonly TextEntry CloudUnknown = new("cloud.unknown", "Unknown cloud '{name}'.");

    /// <summary>What to do about an unknown cloud.</summary>
    public static readonly TextEntry CloudUnknownHint = new("cloud.unknown.hint", "Use public, usgov or china.");

    /// <summary>The Azure CLI cannot be found.</summary>
    public static readonly TextEntry SignInCliMissing = new("sign.in.cli.missing", "The Azure CLI isn't installed or isn't on the PATH.");

    /// <summary>What to do when the Azure CLI cannot be found.</summary>
    public static readonly TextEntry SignInCliMissingHint = new("sign.in.cli.missing.hint", "Install it from https://learn.microsoft.com/cli/azure/install-azure-cli, or use a profile with browser sign-in.");

    /// <summary>The Azure CLI's sign-in has lapsed.</summary>
    public static readonly TextEntry SignInCliLapsed = new("sign.in.cli.lapsed", "The Azure CLI sign-in to tenant {tenant} is no longer valid: {reason}.");

    /// <summary>What to do about a lapsed Azure CLI sign-in.</summary>
    public static readonly TextEntry SignInCliLapsedHint = new("sign.in.cli.lapsed.hint", "Run az login --tenant {tenant}, then try again.");

    /// <summary>The Azure CLI did not answer in time.</summary>
    public static readonly TextEntry SignInCliTimeout = new("sign.in.cli.timeout", "The Azure CLI didn't respond within {seconds} seconds.");

    /// <summary>What to do when the Azure CLI is slow.</summary>
    public static readonly TextEntry SignInCliTimeoutHint = new("sign.in.cli.timeout.hint", "Try again. If it keeps happening, run az account show to check the CLI.");

    /// <summary>The Azure CLI failed for another reason.</summary>
    public static readonly TextEntry SignInCliFailed = new("sign.in.cli.failed", "The Azure CLI couldn't get a token for tenant {tenant} ({code}).");

    /// <summary>A profile that signs in with the Azure CLI cannot sign in from the app.</summary>
    public static readonly TextEntry SignInCliNotHere = new("sign.in.cli.not.here", "Profile {name} uses Azure CLI sign-in. Run az login --tenant {tenant}, then try again.");

    /// <summary>What to do about a lapsed Azure CLI sign-in, where the app can run az login itself.</summary>
    public static readonly TextEntry SignInCliLapsedHereHint = new("sign.in.cli.lapsed.here.hint", "Select Sign in to sign in again.");

    /// <summary>az login ended without signing the person in.</summary>
    public static readonly TextEntry SignInCliLoginFailed = new("sign.in.cli.login.failed", "Azure CLI sign-in to tenant {tenant} failed ({code}).");

    /// <summary>What to do about an az login that failed.</summary>
    public static readonly TextEntry SignInCliLoginFailedHint = new("sign.in.cli.login.failed.hint", "Select Sign in to try again. To see the Azure CLI's own message, run az login --tenant {tenant} in a terminal.");

    /// <summary>az's exit code, where Entra ID gave no code of its own.</summary>
    public static readonly TextEntry SignInCliExit = new("sign.in.cli.exit", "exit code {code}");

    /// <summary>A person has to sign in in a browser.</summary>
    public static readonly TextEntry SignInNeeded = new("sign.in.needed", "Sign in to tenant {tenant} to continue.");

    /// <summary>A kept browser sign-in has lapsed.</summary>
    public static readonly TextEntry SignInLapsed = new("sign.in.lapsed", "Your sign-in to tenant {tenant} is no longer valid: {reason}. Sign in again to continue.");

    /// <summary>Entra ID refused a browser sign-in.</summary>
    public static readonly TextEntry SignInRefused = new("sign.in.refused", "Sign-in to tenant {tenant} failed ({code}).");

    /// <summary>A browser sign-in took too long.</summary>
    public static readonly TextEntry SignInTimeout = new("sign.in.timeout", "Sign-in timed out after {minutes} minutes.");

    /// <summary>What to do about a sign-in that took too long.</summary>
    public static readonly TextEntry SignInTimeoutHint = new("sign.in.timeout.hint", "Sign in again and complete it in the browser window that opens.");

    /// <summary>A browser profile with no app.</summary>
    public static readonly TextEntry SignInNoClient = new("sign.in.no.client", "Profile {name} uses browser sign-in but has no client ID.");

    /// <summary>What to do about a browser profile with no app.</summary>
    public static readonly TextEntry SignInNoClientHint = new("sign.in.no.client.hint", "Set client_id to the client ID of an app registration in the tenant.");

    /// <summary>A profile name that cannot name a file.</summary>
    public static readonly TextEntry SignInBadName = new("sign.in.bad.name", "'{name}' isn't a valid profile name. Use letters, digits, dots, hyphens and underscores.");

    /// <summary>Hint: the app needs consent.</summary>
    public static readonly TextEntry SignInHintConsent = new("sign.in.hint.consent", "The app registration needs admin consent for its permissions. An administrator can grant it in Entra ID.");

    /// <summary>Hint: no such app in the tenant.</summary>
    public static readonly TextEntry SignInHintNoApp = new("sign.in.hint.no.app", "No app registration with this client ID exists in the tenant. Check the profile's client_id.");

    /// <summary>Hint: the app must allow public client flows.</summary>
    public static readonly TextEntry SignInHintPublicClient = new("sign.in.hint.public.client", "Enable public client flows on the app registration (Authentication > Allow public client flows).");

    /// <summary>Hint: the app needs the localhost redirect address.</summary>
    public static readonly TextEntry SignInHintRedirect = new("sign.in.hint.redirect", "Add http://localhost as a Mobile and desktop applications redirect URI on the app registration.");

    /// <summary>Why a sign-in lapsed: unused too long.</summary>
    public static readonly TextEntry LapseUnused = new("lapse.unused", "the refresh token expired after a period of inactivity");

    /// <summary>Why a sign-in lapsed: a sign-in frequency policy.</summary>
    public static readonly TextEntry LapseFrequency = new("lapse.frequency", "a Conditional Access sign-in frequency policy requires a new sign-in");

    /// <summary>Why a sign-in lapsed: revoked.</summary>
    public static readonly TextEntry LapseRevoked = new("lapse.revoked", "the session was revoked by an administrator or by signing out of all sessions");

    /// <summary>Why a sign-in lapsed: a password change.</summary>
    public static readonly TextEntry LapsePasswordChanged = new("lapse.password.changed", "the password was changed or has expired");

    /// <summary>Why a sign-in lapsed: the password expired.</summary>
    public static readonly TextEntry LapsePasswordExpired = new("lapse.password.expired", "the password has expired");

    /// <summary>Why a sign-in lapsed: MFA is now required.</summary>
    public static readonly TextEntry LapseMfaRequired = new("lapse.mfa.required", "MFA is now required");

    /// <summary>Why a sign-in lapsed: the session's MFA expired.</summary>
    public static readonly TextEntry LapseMfaExpired = new("lapse.mfa.expired", "the session's MFA has expired");

    /// <summary>Why a sign-in lapsed: MFA must be set up.</summary>
    public static readonly TextEntry LapseMfaSetup = new("lapse.mfa.setup", "MFA registration is required for this account");

    /// <summary>Why a sign-in lapsed: an external challenge.</summary>
    public static readonly TextEntry LapseExternal = new("lapse.external", "an external authentication challenge wasn't completed");

    /// <summary>Why a sign-in lapsed: the Azure CLI has none for the tenant.</summary>
    public static readonly TextEntry LapseNoSignIn = new("lapse.no.sign.in", "the Azure CLI isn't signed in to this tenant");

    /// <summary>Why a sign-in lapsed: it expired.</summary>
    public static readonly TextEntry LapseExpired = new("lapse.expired", "the token has expired");

    /// <summary>A runbook step's label for the profile it signs in with.</summary>
    public static readonly TextEntry StepProfile = new("step.profile", "profile", kind: TextKind.Label);

    /// <summary>A runbook step's label for the tenant.</summary>
    public static readonly TextEntry StepTenant = new("step.tenant", "tenant", kind: TextKind.Label);

    /// <summary>A runbook step's label for how the profile signs in.</summary>
    public static readonly TextEntry StepSignInMethod = new("step.sign.in.method", "sign-in", kind: TextKind.Label);

    /// <summary>How a profile signs in: the Azure CLI's own sign-in.</summary>
    public static readonly TextEntry StepSignInCli = new("step.sign.in.cli", "Azure CLI");

    /// <summary>How a profile signs in: in a browser, as an app registration of the team's own.</summary>
    public static readonly TextEntry StepSignInBrowser = new("step.sign.in.browser", "Browser, with an app registration");

    /// <summary>A runbook step's label for the services a token is checked for.</summary>
    public static readonly TextEntry StepSignInServices = new("step.sign.in.services", "services", kind: TextKind.Label);

    /// <summary>
    /// The sign-in step, when a service the runbook's steps use needs the person to sign in to it:
    /// the profile's own sign-in may be fine, as Entra ID gives a token for one service at a time.
    /// </summary>
    public static readonly TextEntry StepSignInService = new("step.sign.in.service", "Not signed in to {services}.");

    /// <summary>The last of several services named in a sentence.</summary>
    public static readonly TextEntry StepSignInServicesAnd = new("step.sign.in.services.and", "{rest} and {last}");

    /// <summary>A runbook step's label for who is signed in.</summary>
    public static readonly TextEntry StepAccount = new("step.account", "account", kind: TextKind.Label);

    /// <summary>What the sign-in step gives.</summary>
    public static readonly TextEntry StepSignedIn = new("step.signed.in", "Signed in as {account}.");

    /// <summary>The sign-in step, when the sign-in is not ready.</summary>
    public static readonly TextEntry StepSignInNotReady = new("step.sign.in.not.ready", "Not signed in: {problem}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepSignInNotReadyHint = new("step.sign.in.not.ready.hint", "Sign in from the header, then select Re-run failed steps.");

    /// <summary>The sign-in step, when its runbook is set to another profile than the one open.</summary>
    public static readonly TextEntry StepOtherProfile = new("step.other.profile", "This runbook runs on {profile} only. The open profile is {open}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepOtherProfileHint = new("step.other.profile.hint", "Switch to {profile} from the header, or change the Sign in step's profile on the My runbooks page.");
}
