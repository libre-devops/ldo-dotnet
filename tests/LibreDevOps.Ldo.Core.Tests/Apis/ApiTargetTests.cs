using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Core.Tests.Apis;

[TestClass]
public sealed class ApiTargetTests
{
    private static readonly Uri Base = new("https://cmdb.contoso.example/api/");

    private static readonly Dictionary<string, string> Values = new(StringComparer.Ordinal)
    {
        ["site"] = "LON",
        ["date"] = "2026-12-20",
        ["empty"] = string.Empty,
    };

    [TestMethod]
    [DataRow("v1/changes")]
    [DataRow("/v1/changes")]
    [DataRow("v1/changes/")]
    [DataRow("v1/sites/{site}/changes")]
    [DataRow("v1/items:search")]
    [DataRow("v1/a%20b")]
    [DataRow("v1/a.b/c..d/...")]
    [DataRow("v1/users/avery.quinn@contoso.example")]
    public void A_path_under_the_base_url_can_be_sent(string path) => Assert.IsTrue(ApiTarget.IsPath(path));

    [TestMethod]
    [DataRow("")]
    [DataRow("/")]
    [DataRow("..")]
    [DataRow("v1/../admin")]
    [DataRow("v1/./changes")]
    [DataRow("v1/..")]
    [DataRow("v1/%2e%2e/admin")]
    [DataRow("v1/%2E%2e/admin")]
    [DataRow("v1/.%2e/admin")]
    [DataRow("v1/%2e/admin")]
    [DataRow("v1/%252e%252e/admin")]
    [DataRow("v1//changes")]
    [DataRow("//evil.example/x")]
    [DataRow("v1\\changes")]
    [DataRow("v1/%5Cchanges")]
    [DataRow("v1/a%2Fb")]
    [DataRow("v1/changes?all=true")]
    [DataRow("v1/changes#top")]
    [DataRow("v1/%3F")]
    [DataRow("v1/%23")]
    [DataRow("http:")]
    [DataRow("http://evil.example/v1")]
    [DataRow("https://evil.example/v1")]
    [DataRow("https://svc-ldo@evil.example/")]
    [DataRow("javascript:alert(1)")]
    [DataRow("v1/%")]
    [DataRow("v1/%2")]
    [DataRow("v1/%zz")]
    [DataRow("v1/%FF")]
    public void A_path_that_could_leave_the_base_url_or_be_read_two_ways_is_refused(string path) => Assert.IsFalse(ApiTarget.IsPath(path));

    [TestMethod]
    public void A_path_with_a_control_character_or_too_long_is_refused()
    {
        foreach (string control in new[] { "\n", "\r", "\t", "\u0000", "\u007f", "\u0085" })
        {
            Assert.IsFalse(ApiTarget.IsPath($"v1/{control}changes"), $"U+{(int)control[0]:X4}");
        }

        Assert.IsTrue(ApiTarget.IsPath("v1/" + new string('a', ApiTarget.LongestPath - 3)));
        Assert.IsFalse(ApiTarget.IsPath("v1/" + new string('a', ApiTarget.LongestPath - 2)));
    }

    [TestMethod]
    public void A_path_is_filled_and_each_segment_escaped_on_its_own()
    {
        Dictionary<string, string> values = new(Values, StringComparer.Ordinal) { ["site"] = "Zürich West", ["id"] = "a:b&c=d+e" };

        Assert.AreEqual("v1/sites/Z%C3%BCrich%20West/changes", ApiTarget.Path("CMDB", "v1/sites/{site}/changes", values));
        Assert.AreEqual("v1/items/a%3Ab%26c%3Dd%2Be", ApiTarget.Path("CMDB", "/v1/items/{id}", values));
        Assert.AreEqual("v1/my%20items/", ApiTarget.Path("CMDB", "v1/my%20items/", values));
        Assert.AreEqual("v1/my%20items", ApiTarget.Path("CMDB", "v1/my items", values));
        Assert.AreEqual("v1/site-LON-2026-12-20", ApiTarget.Path("CMDB", "v1/site-{site}-{date}", Values));
        Assert.AreEqual("v1/site-", ApiTarget.Path("CMDB", "v1/site-{empty}", Values));
        Assert.AreEqual("v1/%7Bother%7D", ApiTarget.Path("CMDB", "v1/{other}", Values), "A placeholder with no value stays as written, escaped.");
    }

    [TestMethod]
    public void A_value_that_would_add_a_segment_leave_one_or_be_read_again_is_refused()
    {
        foreach (string value in new[] { "../admin", "..", ".", "a/b", "a\\b", "%2e%2e", "%2F", "a?b", "a#b", "line\nbreak" })
        {
            Dictionary<string, string> values = new(StringComparer.Ordinal) { ["site"] = value };

            InputException error = Assert.ThrowsExactly<InputException>(() => ApiTarget.Path("CMDB", "v1/sites/{site}/changes", values), value);

            Assert.AreEqual("apis.path.value", error.Code, value);
            Assert.AreEqual("apis.path.value.hint", error.Hint?.Code);
        }
    }

    [TestMethod]
    public void A_value_that_makes_a_segment_a_dot_segment_or_empties_it_is_refused()
    {
        Dictionary<string, string> dot = new(StringComparer.Ordinal) { ["site"] = "." };

        Assert.AreEqual("apis.path.value", Assert.ThrowsExactly<InputException>(() => ApiTarget.Path("CMDB", "v1/{site}./changes", dot)).Code);
        Assert.AreEqual("apis.path.value.empty", Assert.ThrowsExactly<InputException>(() => ApiTarget.Path("CMDB", "v1/{empty}/changes", Values)).Code);
    }

    [TestMethod]
    public void A_path_as_written_that_can_not_be_sent_is_a_settings_error() =>
        Assert.AreEqual("apis.path.bad", Assert.ThrowsExactly<ConfigException>(() => ApiTarget.Path("CMDB", "v1/../admin", Values)).Code);

    [TestMethod]
    [DataRow("date")]
    [DataRow("$filter")]
    [DataRow("page[size]")]
    [DataRow("filter.owner")]
    [DataRow("change_window-start")]
    public void A_plain_query_name_can_be_sent(string name) => Assert.IsTrue(ApiTarget.IsQueryName(name));

    [TestMethod]
    [DataRow("")]
    [DataRow("a b")]
    [DataRow("a&b")]
    [DataRow("a=b")]
    [DataRow("a#b")]
    [DataRow("-start")]
    [DataRow("api_key")]
    [DataRow("API_KEY")]
    [DataRow("token")]
    [DataRow("access_token")]
    [DataRow("password")]
    [DataRow("x-api-key")]
    [DataRow("subscription-key")]
    [DataRow("sig")]
    public void A_query_name_that_is_not_a_plain_token_or_names_a_secret_is_refused(string name) => Assert.IsFalse(ApiTarget.IsQueryName(name));

    [TestMethod]
    public void A_query_is_filled_and_a_parameter_left_empty_at_run_is_left_out()
    {
        IReadOnlyList<KeyValuePair<string, string>> sent = ApiTarget.Query(
            "CMDB",
            [new("date", "{date}"), new("site", "{site}"), new("owner", "{empty}"), new("flag", string.Empty), new("from", "{date}T00:00:00Z")],
            Values);

        Assert.AreEqual("date=2026-12-20 site=LON flag= from=2026-12-20T00:00:00Z", string.Join(' ', sent.Select(pair => $"{pair.Key}={pair.Value}")));
    }

    [TestMethod]
    public void A_query_value_with_a_control_character_or_a_name_for_a_secret_is_refused()
    {
        Dictionary<string, string> values = new(StringComparer.Ordinal) { ["site"] = "LON\r\nX-Injected: yes" };

        Assert.AreEqual("apis.query.value", Assert.ThrowsExactly<InputException>(() => ApiTarget.Query("CMDB", [new("site", "{site}")], values)).Code);
        Assert.AreEqual("apis.query.name", Assert.ThrowsExactly<ConfigException>(() => ApiTarget.Query("CMDB", [new("api_key", "abc")], Values)).Code);
        Assert.AreEqual("apis.query.name", Assert.ThrowsExactly<ConfigException>(() => ApiTarget.Query("CMDB", [new("site", "a\nb")], Values)).Code);
        Assert.IsTrue(ApiTarget.IsSecretName("Token"));
        Assert.IsFalse(ApiTarget.IsSecretName("key"));
        Assert.IsFalse(ApiTarget.IsQueryValue(new string('a', ApiTarget.LongestValue + 1)));
    }

    [TestMethod]
    public void Only_the_address_the_path_makes_under_the_base_url_is_under_it()
    {
        Assert.IsTrue(ApiTarget.IsUnder(new Uri("https://cmdb.contoso.example/api/v1/changes"), Base, "v1/changes"));

        // .NET reads an escaped dot segment away, so a path checked only as written could leave the base URL.
        Assert.IsFalse(ApiTarget.IsUnder(new Uri("https://cmdb.contoso.example/api/v1/%2e%2e/admin"), Base, "v1/%2e%2e/admin"));
        Assert.IsFalse(ApiTarget.IsUnder(new Uri("https://evil.example/api/v1/changes"), Base, "v1/changes"));
        Assert.IsFalse(ApiTarget.IsUnder(new Uri("http://cmdb.contoso.example/api/v1/changes"), Base, "v1/changes"));
        Assert.IsFalse(ApiTarget.IsUnder(new Uri("https://cmdb.contoso.example:8443/api/v1/changes"), Base, "v1/changes"));
        Assert.IsFalse(ApiTarget.IsUnder(new Uri("https://svc-ldo@cmdb.contoso.example/api/v1/changes"), Base, "v1/changes"));
    }

    [TestMethod]
    public void The_request_line_is_the_method_and_the_address_as_sent() =>
        Assert.AreEqual("GET https://cmdb.contoso.example/api/v1/changes?date=2026-12-20", ApiTarget.RequestLine(new Uri("https://cmdb.contoso.example/api/v1/changes?date=2026-12-20")));
}
