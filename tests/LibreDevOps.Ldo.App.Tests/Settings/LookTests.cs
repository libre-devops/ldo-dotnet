using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class LookTests
{
    [TestMethod]
    public void Every_theme_choice_is_kept_as_a_word_that_reads_back() =>
        Assert.IsTrue(Enum.GetValues<ThemeChoice>().All(theme => Look.ThemeFrom(Look.Word(theme)) == theme));

    [TestMethod]
    public void Every_set_of_code_colours_is_kept_as_a_word_that_reads_back() =>
        Assert.IsTrue(Enum.GetValues<CodeColours>().All(code => Look.CodeFrom(Look.Word(code)) == code));

    [TestMethod]
    public void Every_choice_of_time_zone_is_kept_as_a_word_that_reads_back()
    {
        Assert.IsTrue(Enum.GetValues<TimesChoice>().All(times => Look.TimesFrom(Look.Word(times)) == times));
        Assert.AreEqual("system", Look.Word((TimesChoice)99));
        Assert.IsNull(Look.TimesFrom("UTC"));
    }

    [TestMethod]
    public void A_value_no_choice_has_is_kept_as_the_apps_own()
    {
        Assert.AreEqual("system", Look.Word((ThemeChoice)99));
        Assert.AreEqual("app", Look.Word((CodeColours)99));
    }

    [TestMethod]
    public void A_word_that_names_nothing_reads_as_nothing()
    {
        Assert.IsNull(Look.ThemeFrom("Light"));
        Assert.IsNull(Look.CodeFrom("rainbow"));
    }
}
