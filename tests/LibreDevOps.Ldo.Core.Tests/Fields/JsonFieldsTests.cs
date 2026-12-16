using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.Core.Tests.Fields;

[TestClass]
public sealed class JsonFieldsTests
{
    private static readonly JsonElement Item = JsonDocument.Parse("""
        {"name": "web01", "zero": 0, "no": false, "nothing": null, "child": {"a": 1}, "list": [1, "two"],
         "count": 3.5, "digits": " 3600 ", "words": "soon", "yes": true,
         "start": "2026-12-16T02:00:00.1234567Z", "local": "2026-12-16T03:00:00+01:00", "plain": "2026-12-16T02:00:00",
         "unknown": "0001-01-01T00:00:00Z", "windows": "1601-01-01T00:00:00Z"}
        """).RootElement.Clone();

    [TestMethod]
    [DataRow("name", "web01")]
    [DataRow("zero", "0")]
    [DataRow("no", "false")]
    [DataRow("nothing", "")]
    [DataRow("missing", "")]
    [DataRow("child", """{"a": 1}""")]
    public void Text_is_empty_only_for_nothing(string name, string text) => Assert.AreEqual(text, JsonFields.Text(Item, name));

    [TestMethod]
    public void A_mapping_or_a_list_of_the_wrong_kind_is_empty()
    {
        Assert.AreEqual(1, JsonFields.Mapping(Item, "child").GetProperty("a").GetInt32());
        Assert.AreEqual("{}", JsonFields.Mapping(Item, "list").GetRawText());
        Assert.AreEqual("{}", JsonFields.Mapping(Item, "missing").GetRawText());
        Assert.HasCount(2, JsonFields.Items(Item, "list"));
        Assert.IsEmpty(JsonFields.Items(Item, "child"));
        Assert.IsEmpty(JsonFields.Items(Item, "missing"));
    }

    [TestMethod]
    [DataRow("yes", true)]
    [DataRow("no", false)]
    [DataRow("zero", null)]
    [DataRow("name", null)]
    [DataRow("nothing", null)]
    [DataRow("missing", null)]
    public void A_flag_is_only_true_or_false(string name, bool? flag) => Assert.AreEqual(flag, JsonFields.Flag(Item, name));

    [TestMethod]
    [DataRow("count", 3.5)]
    [DataRow("zero", 0.0)]
    [DataRow("digits", 3600.0)]
    [DataRow("words", null)]
    [DataRow("yes", null)]
    [DataRow("missing", null)]
    public void A_number_may_come_as_digits_in_a_string(string name, double? number) => Assert.AreEqual(number, JsonFields.Number(Item, name));

    [TestMethod]
    public void A_time_is_read_in_utc_and_a_date_that_means_not_known_is_none()
    {
        Assert.AreEqual(new DateTimeOffset(2026, 12, 16, 2, 0, 0, TimeSpan.Zero).AddTicks(1234567), JsonFields.When(Item, "start"));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 16, 2, 0, 0, TimeSpan.Zero), JsonFields.When(Item, "local"));
        Assert.AreEqual(TimeSpan.Zero, JsonFields.When(Item, "local")?.Offset);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 16, 2, 0, 0, TimeSpan.Zero), JsonFields.When(Item, "plain"));
        Assert.IsNull(JsonFields.When(Item, "unknown"));
        Assert.IsNull(JsonFields.When(Item, "windows"));
        Assert.IsNull(JsonFields.When(Item, "words"));
        Assert.IsNull(JsonFields.When(Item, "zero"));
        Assert.IsNull(JsonFields.When(Item, "missing"));
    }

    [TestMethod]
    public void Something_that_is_not_an_object_has_no_fields()
    {
        JsonElement list = JsonDocument.Parse("[1]").RootElement.Clone();

        Assert.AreEqual(string.Empty, JsonFields.Text(list, "name"));
        Assert.IsNull(JsonFields.When(default, "start"));
    }
}
