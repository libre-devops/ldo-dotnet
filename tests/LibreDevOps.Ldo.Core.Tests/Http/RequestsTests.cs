using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class RequestsTests
{
    [TestMethod]
    public void A_read_is_a_get_with_no_body_and_its_query_encoded_with_nothing_left_out()
    {
        ReadRequest read = new("/x/{id}", "/x/1", [new("$filter", "a eq 'b c' and d/e+f"), new("~ok_-.", "~ok_-.")]);

        Assert.AreEqual(HttpMethod.Get, read.Method);
        Assert.AreEqual("/x/{id}", read.Template);
        Assert.AreEqual("/x/1", read.Path);
        Assert.AreEqual("%24filter=a%20eq%20%27b%20c%27%20and%20d%2Fe%2Bf&~ok_-.=~ok_-.", read.Query);
        Assert.AreEqual("/x/1?" + read.Query, read.Target);
        Assert.IsTrue(read.Json.IsEmpty);
    }

    [TestMethod]
    public void A_read_with_no_query_has_none() =>
        Assert.IsNull(new ReadRequest("/x", "/x", []).Query);

    [TestMethod]
    public void A_write_is_never_a_get() =>
        Assert.ThrowsExactly<ArgumentException>(() => new WriteRequest(HttpMethod.Get, "/x", "/x", "{}"u8.ToArray()));

    [TestMethod]
    public void A_request_needs_a_path() =>
        Assert.ThrowsExactly<ArgumentException>(() => new ReadRequest("/x", " "));

    [TestMethod]
    public void A_write_remembers_whether_an_empty_answer_is_allowed()
    {
        WriteRequest write = new(HttpMethod.Put, "/x", "/x", "{}"u8.ToArray(), emptyAnswerAllowed: true);

        Assert.IsTrue(write.EmptyAnswerAllowed);
        Assert.AreEqual("{}", System.Text.Encoding.UTF8.GetString(write.Json.Span));
    }

    [TestMethod]
    public void A_token_never_shows_its_text()
    {
        BearerToken token = new("secret-text", DateTimeOffset.UnixEpoch);
        using HttpRequestMessage message = new();

        token.ApplyTo(message);

        Assert.AreEqual("[token]", token.ToString());
        Assert.AreEqual(DateTimeOffset.UnixEpoch, token.ExpiresOn);
        Assert.AreEqual("Bearer secret-text", message.Headers.Authorization?.ToString());
    }
}
