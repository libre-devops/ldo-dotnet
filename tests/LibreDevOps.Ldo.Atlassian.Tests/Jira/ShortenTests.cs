using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class ShortenTests
{
    [TestMethod]
    public void Text_that_fits_is_kept_whole()
    {
        Assert.AreEqual("pc-01", Shorten.To("pc-01", 5));
        Assert.AreEqual(string.Empty, Shorten.To(string.Empty, 0));
    }

    [TestMethod]
    public void Text_that_does_not_fit_keeps_its_start_and_ends_in_three_full_stops()
    {
        Assert.AreEqual("abcdefg...", Shorten.To("abcdefghijk", 10));
        Assert.AreEqual("...", Shorten.Mark);
    }

    [TestMethod]
    public void The_spaces_before_the_mark_are_dropped() =>
        Assert.AreEqual("abcd...", Shorten.To("abcd efgh", 8));

    [TestMethod]
    public void A_character_of_two_units_is_never_cut_in_half()
    {
        string text = "aaaaaa\U0001F600bcdef";

        Assert.AreEqual("aaaaaa...", Shorten.To(text, 10));
        Assert.AreEqual("aaaaaa\U0001F600...", Shorten.To(text, 11));
    }

    [TestMethod]
    public void It_takes_no_null() =>
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Shorten.To(null!, 3));
}
