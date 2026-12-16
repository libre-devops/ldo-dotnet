using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Errors;

[TestClass]
public sealed class LdoExceptionTests
{
    private static readonly TextEntry What = new("test.error.what", "{api}: HTTP {status}");
    private static readonly TextEntry Hint = new("test.error.hint", "Try again in a minute.");

    [TestMethod]
    public void An_error_carries_its_code_its_sentence_and_its_hint()
    {
        InputException error = new(What.With(new TextValue("api", "Microsoft Graph"), new TextValue("status", 400)), Hint.With());

        Assert.AreEqual("test.error.what", error.Code);
        Assert.AreEqual("Microsoft Graph: HTTP 400", error.Message);
        Assert.AreEqual("Try again in a minute.", error.Hint?.ToString());
    }

    [TestMethod]
    public void An_api_error_keeps_what_the_service_said()
    {
        InvalidOperationException inner = new("underneath");
        ApiException error = new(What.With(new TextValue("api", "Microsoft Graph"), new TextValue("status", 403)), null, inner)
        {
            Api = "Microsoft Graph",
            Status = 403,
            ServiceCode = "Authorization_RequestDenied",
            RequestId = "00000000-0000-0000-0000-000000000001",
        };

        Assert.AreEqual(403, error.Status);
        Assert.AreEqual("Authorization_RequestDenied", error.ServiceCode);
        Assert.AreEqual("00000000-0000-0000-0000-000000000001", error.RequestId);
        Assert.AreSame(inner, error.InnerException);
        Assert.IsNull(error.Hint);
    }

    [TestMethod]
    public void A_sign_in_error_says_which_resource_needs_the_person()
    {
        SignInNeededException error = new(What.With(new TextValue("api", "Entra"), new TextValue("status", 401)))
        {
            TenantId = "00000000-0000-0000-0000-0000000000aa",
            Scope = "https://graph.microsoft.com/.default",
            CanSignInHere = true,
        };

        Assert.IsInstanceOfType<AuthException>(error);
        Assert.AreEqual("https://graph.microsoft.com/.default", error.Scope);
        Assert.IsTrue(error.CanSignInHere);
    }

    [TestMethod]
    public void A_claims_challenge_never_shows_its_text()
    {
        ClaimsChallenge challenge = new(401, "the-claims-text");

        Assert.AreEqual(401, challenge.Status);
        Assert.AreEqual("[claims challenge]", challenge.ToString());
        Assert.AreEqual("[claims challenge]", $"{challenge}");
    }
}
