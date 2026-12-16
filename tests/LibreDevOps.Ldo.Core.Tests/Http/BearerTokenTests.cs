using System.Buffers.Text;
using System.Text;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class BearerTokenTests
{
    private static readonly DateTimeOffset Expiry = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void A_token_never_shows_its_text() =>
        Assert.AreEqual("[token]", new BearerToken("secret-text", Expiry).ToString());

    [TestMethod]
    public void A_claim_is_read_from_the_payload()
    {
        BearerToken token = new(Jwt("""{"oid":"o-1","tid":"t-1","name":"Alex","exp":1700000000}"""), Expiry);

        Assert.AreEqual("o-1", token.Claim("oid"));
        Assert.AreEqual("Alex", token.Claim("name"));
        Assert.IsNull(token.Claim("exp"));
        Assert.IsNull(token.Claim("upn"));
        Assert.IsTrue(token.HasClaim("exp"));
        Assert.IsFalse(token.HasClaim("upn"));
        Assert.IsFalse(new BearerToken(Jwt("{\"roles\":null}"), Expiry).HasClaim("roles"));
        Assert.IsFalse(new BearerToken("plain", Expiry).HasClaim("oid"));
    }

    [TestMethod]
    [DataRow("not-a-jwt")]
    [DataRow("a.b")]
    [DataRow("a.%%%.c")]
    [DataRow("a.bm90IGpzb24.c")]
    [DataRow("a.WzEsMl0.c")]
    public void A_token_that_is_not_a_json_web_token_has_no_claims(string text) =>
        Assert.IsNull(new BearerToken(text, Expiry).Claim("oid"));

    private static string Jwt(string payload) => "eyJhbGciOiJub25lIn0." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload)) + ".sig";
}
