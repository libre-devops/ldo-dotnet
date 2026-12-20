namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>How a run of the Azure CLI's own sign-in ended.</summary>
/// <param name="End">How it ended.</param>
/// <param name="ExitCode">az's exit code, or zero when it was not run or was ended.</param>
/// <param name="Said">
/// What az wrote as its errors. It is searched for Entra ID's code and never shown: it is az's own
/// output, which the app does not vouch for.
/// </param>
public sealed record CliSignInResult(CliSignInEnd End, int ExitCode, string Said);
