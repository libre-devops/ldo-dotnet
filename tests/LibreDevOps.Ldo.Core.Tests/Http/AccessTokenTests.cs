using System.Buffers.Text;
using System.Text;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class AccessTokenTests
{
    private static readonly DateTimeOffset Expiry = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void A_token_never_shows_its_text() =>
        Assert.AreEqual("[token]", new AccessToken("secret-text", Expiry).ToString());

    [TestMethod]
    public void A_claim_is_read_from_the_payload()
    {
        AccessToken token = new(Jwt("""{"oid":"o-1","tid":"t-1","name":"Alex","exp":1700000000}"""), Expiry);

        Assert.AreEqual("o-1", token.Claim("oid"));
        Assert.AreEqual("Alex", token.Claim("name"));
        Assert.IsNull(token.Claim("exp"));
        Assert.IsNull(token.Claim("upn"));
        Assert.IsTrue(token.HasClaim("exp"));
        Assert.IsFalse(token.HasClaim("upn"));
        Assert.IsFalse(new AccessToken(Jwt("{\"roles\":null}"), Expiry).HasClaim("roles"));
        Assert.IsFalse(new AccessToken("plain", Expiry).HasClaim("oid"));
    }

    [TestMethod]
    [DataRow("not-a-jwt")]
    [DataRow("a.b")]
    [DataRow("a.%%%.c")]
    [DataRow("a.bm90IGpzb24.c")]
    [DataRow("a.WzEsMl0.c")]
    public void A_token_that_is_not_a_json_web_token_has_no_claims(string text) =>
        Assert.IsNull(new AccessToken(text, Expiry).Claim("oid"));

    [TestMethod]
    public void A_bearer_token_goes_in_the_header_as_bearer()
    {
        using HttpRequestMessage request = new();

        new AccessToken("abc", Expiry).ApplyTo(request);

        Assert.AreEqual("Bearer abc", request.Headers.Authorization?.ToString());
    }

    [TestMethod]
    public void An_account_and_its_api_token_go_together_as_basic_and_never_lapse()
    {
        using HttpRequestMessage request = new();
        AccessToken token = AccessToken.Basic("a.fraser@contoso.example", "not-a-real-token");

        token.ApplyTo(request);

        Assert.AreEqual("Basic", request.Headers.Authorization?.Scheme);
        Assert.AreEqual("a.fraser@contoso.example:not-a-real-token", Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization!.Parameter!)));
        Assert.AreEqual((DateTimeOffset.MaxValue, "[token]", null), (token.ExpiresOn, token.ToString(), token.Claim("sub")));
    }

    [TestMethod]
    public void No_sign_in_puts_no_authorization_header_and_never_lapses()
    {
        using HttpRequestMessage request = new();

        AccessToken.None.ApplyTo(request);

        Assert.IsNull(request.Headers.Authorization);
        Assert.AreEqual((DateTimeOffset.MaxValue, "[token]"), (AccessToken.None.ExpiresOn, AccessToken.None.ToString()));
    }

    [TestMethod]
    [DataRow("", "secret")]
    [DataRow("a@contoso.example", " ")]
    [DataRow("a:b@contoso.example", "secret")]
    public void Basic_needs_an_account_without_a_colon_and_a_secret(string account, string secret) =>
        Assert.ThrowsExactly<ArgumentException>(() => AccessToken.Basic(account, secret));

    private static string Jwt(string payload) => "eyJhbGciOiJub25lIn0." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload)) + ".sig";
}
