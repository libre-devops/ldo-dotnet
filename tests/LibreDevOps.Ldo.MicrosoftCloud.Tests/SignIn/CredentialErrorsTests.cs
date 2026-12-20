using Azure.Core;
using Azure.Identity;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;

[TestClass]
public sealed class CredentialErrorsTests
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private const string Scope = "https://graph.microsoft.com/.default";
    private static readonly TenantProfile Profile = new("contoso", Tenant, SignInMethod.AzureCli, Cloud.Public);
    private static readonly TimeSpan CliLimit = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan BrowserLimit = TimeSpan.FromMinutes(5);

    [TestMethod]
    public void No_azure_cli_is_a_profile_problem_with_where_to_get_it()
    {
        LdoException error = CredentialErrors.FromCli(new CredentialUnavailableException("Azure CLI not installed"), Profile, Scope, CliLimit);

        Assert.IsInstanceOfType<ConfigException>(error);
        Assert.AreEqual("The Azure CLI isn't installed or isn't on the PATH.", error.Message);
        Assert.Contains("install-azure-cli", error.Hint?.ToString() ?? string.Empty);
    }

    [TestMethod]
    public void Where_the_app_can_run_az_login_a_lapsed_azure_cli_sign_in_says_to_sign_in_here()
    {
        SignInNeededException error = AsNeeded(CredentialErrors.FromCli(
            new CredentialUnavailableException("Please run 'az login' to set up account"), Profile, Scope, CliLimit, canSignInHere: true));

        Assert.AreEqual(("sign.in.cli.lapsed", "sign.in.cli.lapsed.here.hint"), (error.Code, error.Hint?.Code));
        Assert.IsTrue(error.CanSignInHere);
    }

    [TestMethod]
    public void An_az_login_that_entra_refused_keeps_entras_code_and_nothing_else_az_said()
    {
        CliSignInResult result = new(CliSignInEnd.Failed, 1, "ERROR: AADSTS50076: Due to a configuration change made by your administrator, you must use multi-factor authentication. Trace ID: made-up");

        LdoException error = CredentialErrors.FromCliSignIn(result, Profile, BrowserLimit);

        Assert.IsInstanceOfType<AuthException>(error);
        Assert.AreEqual("sign.in.cli.login.failed", error.Code);
        Assert.AreEqual($"Azure CLI sign-in to tenant {Tenant} failed (AADSTS50076).", error.Message);
        Assert.Contains($"az login --tenant {Tenant}", error.Hint?.ToString() ?? string.Empty);
        Assert.DoesNotContain("Trace ID", error.Message + error.Hint, StringComparison.Ordinal);
    }

    [TestMethod]
    public void An_az_login_that_failed_with_no_code_of_entras_gives_azs_exit_code()
    {
        LdoException error = CredentialErrors.FromCliSignIn(new CliSignInResult(CliSignInEnd.Failed, 2, "ERROR: no such thing"), Profile, BrowserLimit);

        Assert.AreEqual($"Azure CLI sign-in to tenant {Tenant} failed (exit code 2).", error.Message);
    }

    [TestMethod]
    public void An_az_login_not_finished_in_time_and_no_az_at_all_say_so()
    {
        LdoException late = CredentialErrors.FromCliSignIn(new CliSignInResult(CliSignInEnd.TimedOut, 0, string.Empty), Profile, BrowserLimit);
        LdoException none = CredentialErrors.FromCliSignIn(new CliSignInResult(CliSignInEnd.NotInstalled, 0, string.Empty), Profile, BrowserLimit);

        Assert.AreEqual(("sign.in.timeout", "Sign-in timed out after 5 minutes."), (late.Code, late.Message));
        Assert.IsInstanceOfType<AuthException>(late);
        Assert.AreEqual("sign.in.cli.missing", none.Code);
        Assert.IsInstanceOfType<ConfigException>(none);
    }

    [TestMethod]
    public void No_azure_cli_sign_in_is_a_sign_in_the_person_does_in_a_terminal()
    {
        SignInNeededException error = AsNeeded(CredentialErrors.FromCli(new CredentialUnavailableException("Please run 'az login' to set up account"), Profile, Scope, CliLimit));

        Assert.AreEqual($"The Azure CLI sign-in to tenant {Tenant} is no longer valid: the Azure CLI isn't signed in to this tenant.", error.Message);
        Assert.AreEqual($"Run az login --tenant {Tenant}, then try again.", error.Hint?.ToString());
        Assert.IsFalse(error.CanSignInHere);
        Assert.AreEqual(Scope, error.Scope);
        Assert.AreEqual(Tenant, error.TenantId);
        Assert.IsNull(error.EntraCode);
    }

    [TestMethod]
    public void A_lapse_reported_by_the_azure_cli_gives_its_reason_and_code()
    {
        AuthenticationFailedException failed = new("Azure CLI authentication failed due to an unknown error. ERROR: AADSTS700082: The refresh token has expired due to inactivity.");

        SignInNeededException error = AsNeeded(CredentialErrors.FromCli(failed, Profile, Scope, CliLimit));

        Assert.EndsWith("is no longer valid: the refresh token expired after a period of inactivity.", error.Message);
        Assert.AreEqual("AADSTS700082", error.EntraCode);
    }

    [TestMethod]
    public void An_azure_cli_that_cannot_log_in_any_more_has_lapsed() =>
        Assert.EndsWith(
            "is no longer valid: the token has expired.",
            AsNeeded(CredentialErrors.FromCli(new CredentialUnavailableException("Azure CLI could not login. Interactive login is required."), Profile, Scope, CliLimit)).Message);

    [TestMethod]
    public void A_slow_azure_cli_says_how_long_it_was_given()
    {
        LdoException timedOut = CredentialErrors.FromCli(new AuthenticationFailedException("Azure CLI authentication timed out."), Profile, Scope, CliLimit);
        LdoException cancelled = CredentialErrors.FromCli(new OperationCanceledException(), Profile, Scope, CliLimit);

        Assert.AreEqual("The Azure CLI didn't respond within 30 seconds.", timedOut.Message);
        Assert.AreEqual(timedOut.Message, cancelled.Message);
        Assert.IsInstanceOfType<AuthException>(timedOut);
    }

    [TestMethod]
    public void Any_other_azure_cli_failure_names_the_code_and_never_repeats_what_the_cli_printed()
    {
        AuthenticationFailedException withCode = new("Azure CLI authentication failed due to an unknown error. ERROR: AADSTS90002: Tenant 'secret-name' not found.");
        AuthenticationFailedException withoutCode = new("Azure CLI authentication failed due to an unknown error. Traceback: secret-name");

        LdoException coded = CredentialErrors.FromCli(withCode, Profile, Scope, CliLimit);
        LdoException uncoded = CredentialErrors.FromCli(withoutCode, Profile, Scope, CliLimit);

        Assert.AreEqual($"The Azure CLI couldn't get a token for tenant {Tenant} (AADSTS90002).", coded.Message);
        Assert.AreEqual($"The Azure CLI couldn't get a token for tenant {Tenant} (AuthenticationFailedException).", uncoded.Message);
        Assert.DoesNotContain("secret-name", coded.Message + uncoded.Message);
    }

    [TestMethod]
    public void A_browser_profile_that_needs_the_person_offers_a_sign_in_here()
    {
        AuthenticationRequiredException required = new("Interactive authentication is needed to acquire token. Call Authenticate to interactively authenticate.", new TokenRequestContext([Scope]));

        SignInNeededException error = AsNeeded(CredentialErrors.FromInteractive(required, Profile, Scope, BrowserLimit));

        Assert.AreEqual($"Sign in to tenant {Tenant} to continue.", error.Message);
        Assert.IsTrue(error.CanSignInHere);
    }

    [TestMethod]
    public void A_kept_browser_sign_in_that_lapsed_says_why_and_offers_a_sign_in_here()
    {
        AuthenticationFailedException failed = new("InteractiveBrowserCredential authentication failed.", new InvalidOperationException("AADSTS50173: The provided grant has expired due to it being revoked."));

        SignInNeededException error = AsNeeded(CredentialErrors.FromInteractive(failed, Profile, Scope, BrowserLimit));

        Assert.AreEqual($"Your sign-in to tenant {Tenant} is no longer valid: the session was revoked by an administrator or by signing out of all sessions. Sign in again to continue.", error.Message);
        Assert.AreEqual("AADSTS50173", error.EntraCode);
        Assert.IsTrue(error.CanSignInHere);
    }

    [TestMethod]
    public void An_invalid_grant_without_a_known_code_has_expired() =>
        Assert.Contains(
            "is no longer valid: the token has expired.",
            AsNeeded(CredentialErrors.FromInteractive(new AuthenticationFailedException("failed", new InvalidOperationException("invalid_grant")), Profile, Scope, BrowserLimit)).Message);

    [TestMethod]
    public void A_browser_sign_in_left_unfinished_says_how_long_it_was_given()
    {
        LdoException error = CredentialErrors.FromInteractive(new OperationCanceledException(), Profile, Scope, BrowserLimit);

        Assert.AreEqual("Sign-in timed out after 5 minutes.", error.Message);
        Assert.IsNotNull(error.Hint);
    }

    [TestMethod]
    [DataRow("AADSTS65001: The user or administrator has not consented to use the application.", "The app registration needs admin consent")]
    [DataRow("The app needs Consent first.", "The app registration needs admin consent")]
    [DataRow("AADSTS700016: Application with identifier 'x' was not found in the directory.", "No app registration with this client ID")]
    [DataRow("AADSTS7000218: The request body must contain client_assertion or client_secret.", "Allow public client flows")]
    [DataRow("AADSTS50011: The redirect URI specified in the request does not match.", "Add http://localhost")]
    public void A_refused_browser_sign_in_says_what_to_fix_on_the_app(string inner, string hint)
    {
        LdoException error = CredentialErrors.FromInteractive(new AuthenticationFailedException("failed", new InvalidOperationException(inner)), Profile, Scope, BrowserLimit);

        Assert.StartsWith($"Sign-in to tenant {Tenant} failed (", error.Message);
        Assert.Contains(hint, error.Hint?.ToString() ?? string.Empty);
    }

    [TestMethod]
    public void A_refusal_with_no_code_or_known_text_has_no_hint()
    {
        LdoException error = CredentialErrors.FromInteractive(new CredentialUnavailableException("The platform cannot protect the cache."), Profile, Scope, BrowserLimit);

        Assert.AreEqual($"Sign-in to tenant {Tenant} failed (CredentialUnavailableException).", error.Message);
        Assert.IsNull(error.Hint);
    }

    private static SignInNeededException AsNeeded(LdoException error)
    {
        Assert.IsInstanceOfType<SignInNeededException>(error);
        return (SignInNeededException)error;
    }
}
