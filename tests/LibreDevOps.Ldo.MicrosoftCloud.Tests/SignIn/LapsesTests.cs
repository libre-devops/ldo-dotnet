using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;

[TestClass]
public sealed class LapsesTests
{
    [TestMethod]
    [DataRow("AADSTS700082: The refresh token has expired due to inactivity.", "the refresh token expired after a period of inactivity")]
    [DataRow("AADSTS70044: The session has expired or is invalid due to sign-in frequency checks.", "a Conditional Access sign-in frequency policy requires a new sign-in")]
    [DataRow("AADSTS50173: The provided grant has expired due to it being revoked.", "the session was revoked by an administrator or by signing out of all sessions")]
    [DataRow("AADSTS50133: Session is invalid due to expiration or recent password change.", "the password was changed or has expired")]
    [DataRow("AADSTS50055: The password is expired.", "the password has expired")]
    [DataRow("AADSTS50076: Due to a configuration change made by your administrator, you must use MFA.", "MFA is now required")]
    [DataRow("AADSTS50078: Presented multi-factor authentication has expired.", "the session's MFA has expired")]
    [DataRow("AADSTS50079: The user is required to use multi-factor authentication.", "MFA registration is required for this account")]
    [DataRow("AADSTS50158: External security challenge not satisfied.", "an external authentication challenge wasn't completed")]
    public void Each_code_in_the_table_gives_its_reason(string message, string reason) =>
        Assert.AreEqual(reason, Lapses.Reason(message)?.ToString());

    [TestMethod]
    public void A_known_code_wins_over_the_advice_to_run_az_login() =>
        Assert.AreEqual("the password has expired", Lapses.Reason("AADSTS50055: expired. Please run 'az login' to set up account.")?.ToString());

    [TestMethod]
    public void The_first_code_in_the_table_counts_and_unknown_codes_are_passed_over()
    {
        const string Message = "AADSTS90002: no such thing. Then AADSTS50078, then AADSTS50055.";

        Assert.AreEqual("the session's MFA has expired", Lapses.Reason(Message)?.ToString());
        Assert.AreEqual("AADSTS90002 AADSTS50078 AADSTS50055", string.Join(' ', Lapses.Codes(Message)));
    }

    [TestMethod]
    public void A_message_saying_to_run_az_login_means_no_sign_in_for_the_tenant() =>
        Assert.AreEqual("the Azure CLI isn't signed in to this tenant", Lapses.Reason("Please run 'az login' to set up account")?.ToString());

    [TestMethod]
    [DataRow("AADSTS65001: The user or administrator has not consented.")]
    [DataRow("Unable to get authority configuration for https://login.microsoftonline.com/nope")]
    [DataRow("No connection could be made.")]
    public void Consent_an_unknown_tenant_and_a_broken_connection_are_not_lapses(string message) =>
        Assert.IsNull(Lapses.Reason(message));
}
