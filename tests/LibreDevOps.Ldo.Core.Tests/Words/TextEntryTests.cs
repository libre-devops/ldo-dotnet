using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Words;

[TestClass]
public sealed class TextEntryTests
{
    [TestMethod]
    public void A_place_is_filled_by_the_value_of_its_name()
    {
        TextEntry entry = new("test.greeting", "{api}: HTTP {status}");

        string text = entry.Format(new TextValue("status", 429), new TextValue("api", "Microsoft Graph"));

        Assert.AreEqual("Microsoft Graph: HTTP 429", text);
    }

    [TestMethod]
    public void A_place_with_no_value_is_an_error_that_names_the_text_and_the_place()
    {
        TextEntry entry = new("test.missing", "Signed in as {name}");

        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => entry.Format());

        StringAssert.Contains(error.Message, "test.missing", StringComparison.Ordinal);
        StringAssert.Contains(error.Message, "name", StringComparison.Ordinal);
    }

    [TestMethod]
    public void A_place_that_never_closes_is_an_error() =>
        Assert.ThrowsExactly<FormatException>(() => new TextEntry("test.open", "Signed in as {name").Format());

    [TestMethod]
    [DataRow(0, "0 roles")]
    [DataRow(1, "1 role")]
    [DataRow(2, "2 roles")]
    public void A_count_picks_the_plural_unless_it_is_one(int count, string expected)
    {
        TextEntry entry = new("test.roles", "{count} role", "{count} roles");

        Assert.AreEqual(expected, entry.FormatCount(count));
    }

    [TestMethod]
    public void A_number_is_written_the_same_way_whatever_the_machine_is_set_to()
    {
        TextEntry entry = new("test.number", "{seconds} s");

        Assert.AreEqual("1.5 s", entry.Format(new TextValue("seconds", 1.5)));
    }

    [TestMethod]
    public void A_phrase_keeps_the_text_and_its_values_and_fills_them_when_read()
    {
        TextEntry entry = new("test.phrase", "{api} did not answer");

        Phrase phrase = entry.With(new TextValue("api", "Resource Manager"));

        Assert.AreEqual("test.phrase", phrase.Code);
        Assert.AreEqual("Resource Manager did not answer", phrase.ToString());
    }
}
