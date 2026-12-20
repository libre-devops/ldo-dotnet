using Azure.Identity;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// The only code that reads Azure.Identity's errors. It keeps their kind and Entra ID's code, and
/// nothing else: a message can hold the Azure CLI's own output, so it is searched, never shown.
/// </summary>
internal static class CredentialErrors
{
    /// <summary>Turns a failure of the Azure CLI's credential into one of the app's errors.</summary>
    /// <param name="error">What Azure.Identity threw.</param>
    /// <param name="profile">The profile.</param>
    /// <param name="scope">The scope asked for.</param>
    /// <param name="limit">The longest az was given.</param>
    /// <param name="canSignInHere">Whether the app can run az login for the person, so the way out is its own Sign in.</param>
    public static LdoException FromCli(Exception error, TenantProfile profile, string scope, TimeSpan limit, bool canSignInHere = false)
    {
        TextValue tenant = new("tenant", profile.TenantId);
        string message = TextOf(error);
        if (error is CredentialUnavailableException && message.Contains("not installed", StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigException(CloudTexts.SignInCliMissing.With(), CloudTexts.SignInCliMissingHint.With());
        }

        if (error is OperationCanceledException || message.Contains("timed out", StringComparison.OrdinalIgnoreCase))
        {
            return new AuthException(CloudTexts.SignInCliTimeout.With(new TextValue("seconds", limit.TotalSeconds)), CloudTexts.SignInCliTimeoutHint.With());
        }

        Phrase? reason = Lapses.Reason(message) ?? (error is CredentialUnavailableException ? CloudTexts.LapseExpired.With() : null);
        if (reason is not null)
        {
            Phrase hint = canSignInHere ? CloudTexts.SignInCliLapsedHereHint.With() : CloudTexts.SignInCliLapsedHint.With(tenant);
            return new SignInNeededException(CloudTexts.SignInCliLapsed.With(tenant, new TextValue("reason", reason)), hint)
            {
                TenantId = profile.TenantId,
                Scope = scope,
                EntraCode = Lapses.Codes(message).FirstOrDefault(),
                CanSignInHere = canSignInHere,
            };
        }

        string code = Lapses.Codes(message).FirstOrDefault() ?? error.GetType().Name;
        return new AuthException(CloudTexts.SignInCliFailed.With(tenant, new TextValue("code", code)));
    }

    /// <summary>
    /// Turns a run of az login that did not sign the person in into one of the app's errors. What az
    /// wrote is searched for Entra ID's code and for a reason the app knows, and is never shown.
    /// </summary>
    /// <param name="result">How az ended.</param>
    /// <param name="profile">The profile.</param>
    /// <param name="limit">The longest the person was given.</param>
    public static LdoException FromCliSignIn(CliSignInResult result, TenantProfile profile, TimeSpan limit) => result.End switch
    {
        CliSignInEnd.NotInstalled => new ConfigException(CloudTexts.SignInCliMissing.With(), CloudTexts.SignInCliMissingHint.With()),
        CliSignInEnd.TimedOut => new AuthException(CloudTexts.SignInTimeout.With(new TextValue("minutes", limit.TotalMinutes)), CloudTexts.SignInTimeoutHint.With()),
        CliSignInEnd.SignedIn or CliSignInEnd.Failed or _ => new AuthException(
            CloudTexts.SignInCliLoginFailed.With(
                new TextValue("tenant", profile.TenantId),
                new TextValue("code", Lapses.Codes(result.Said).FirstOrDefault() ?? CloudTexts.SignInCliExit.Format(new TextValue("code", result.ExitCode)))),
            CloudTexts.SignInCliLoginFailedHint.With(new TextValue("tenant", profile.TenantId))),
    };

    /// <summary>Turns a failure of the browser credential into one of the app's errors.</summary>
    public static LdoException FromInteractive(Exception error, TenantProfile profile, string scope, TimeSpan limit)
    {
        TextValue tenant = new("tenant", profile.TenantId);
        if (error is AuthenticationRequiredException)
        {
            return new SignInNeededException(CloudTexts.SignInNeeded.With(tenant)) { TenantId = profile.TenantId, Scope = scope, CanSignInHere = true };
        }

        if (error is OperationCanceledException)
        {
            return new AuthException(CloudTexts.SignInTimeout.With(new TextValue("minutes", limit.TotalMinutes)), CloudTexts.SignInTimeoutHint.With());
        }

        string message = TextOf(error);
        string? code = Lapses.Codes(message).FirstOrDefault();
        Phrase? reason = Lapses.Reason(message) ?? (message.Contains("invalid_grant", StringComparison.Ordinal) ? CloudTexts.LapseExpired.With() : null);
        if (reason is not null)
        {
            return new SignInNeededException(CloudTexts.SignInLapsed.With(tenant, new TextValue("reason", reason)))
            {
                TenantId = profile.TenantId,
                Scope = scope,
                EntraCode = code,
                CanSignInHere = true,
            };
        }

        return new AuthException(CloudTexts.SignInRefused.With(tenant, new TextValue("code", code ?? error.GetType().Name)), HintFor(message));
    }

    private static Phrase? HintFor(string message)
    {
        if (message.Contains("AADSTS65001", StringComparison.Ordinal) || message.Contains("consent", StringComparison.OrdinalIgnoreCase))
        {
            return CloudTexts.SignInHintConsent.With();
        }

        if (message.Contains("AADSTS700016", StringComparison.Ordinal))
        {
            return CloudTexts.SignInHintNoApp.With();
        }

        if (message.Contains("AADSTS7000218", StringComparison.Ordinal))
        {
            return CloudTexts.SignInHintPublicClient.With();
        }

        return message.Contains("AADSTS50011", StringComparison.Ordinal) ? CloudTexts.SignInHintRedirect.With() : null;
    }

    // The message and the one beneath it: MSAL's own error, with Entra ID's code, is the inner one.
    private static string TextOf(Exception error) => error.Message + "\n" + error.InnerException?.Message;
}
