using LibreDevOps.Ldo.App.Diagnostics;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.App.Tests.Diagnostics;

[TestClass]
public sealed class CurlTextTests
{
    private static readonly HttpExchange Read = new()
    {
        Api = "graph",
        Method = "GET",
        Url = new Uri("https://graph.microsoft.com/v1.0/me?$select=id"),
        Send = 1,
        SentOnce = false,
        At = DateTimeOffset.UnixEpoch,
        AuthScheme = "Bearer",
    };

    [TestMethod]
    public void A_read_asks_the_shell_for_the_token() =>
        Assert.AreEqual(
            """curl 'https://graph.microsoft.com/v1.0/me?$select=id' -H "Authorization: Bearer $TOKEN" -H 'Accept: application/json'""",
            CurlText.Of(Read));

    [TestMethod]
    public void A_write_sends_its_body_with_any_single_quote_in_it_kept()
    {
        HttpExchange write = Read with { Method = "POST", Url = new Uri("https://site.example/rest/api/3/issue/OPS-1/comment"), AuthScheme = "Basic", RequestJson = """{"text":"it's done"}""" };

        Assert.AreEqual(
            """curl -X POST 'https://site.example/rest/api/3/issue/OPS-1/comment' -u "$EMAIL:$TOKEN" -H 'Accept: application/json' -H 'Content-Type: application/json' --data-raw '{"text":"it'\''s done"}'""",
            CurlText.Of(write));
    }

    [TestMethod]
    public void A_cut_body_is_said_first_and_a_request_with_no_sign_in_has_no_header()
    {
        string text = CurlText.Of(Read with { Method = "POST", AuthScheme = null, RequestJson = "{", RequestJsonCut = true });

        Assert.AreEqual(
            "# The body was cut at 16 KB: this is not all of it.\ncurl -X POST 'https://graph.microsoft.com/v1.0/me?$select=id' -H 'Accept: application/json' -H 'Content-Type: application/json' --data-raw '{'",
            text);
    }

    [TestMethod]
    [DataRow("plain", "'plain'", DisplayName = "plain")]
    [DataRow("'", "''\\'''", DisplayName = "a quote")]
    [DataRow("$(rm -rf ~) `x` \"y\"", "'$(rm -rf ~) `x` \"y\"'", DisplayName = "what a shell would run, kept as text")]
    public void Text_is_quoted_so_a_shell_takes_it_as_it_is(string text, string quoted) =>
        Assert.AreEqual(quoted, CurlText.Quoted(text));

    [TestMethod]
    public void It_takes_no_null() =>
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => CurlText.Of(null!));
}
