using System.Reflection;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Words;

[TestClass]
public sealed partial class AppTextsTests
{
    [TestMethod]
    public void Every_text_loads_and_is_found_by_its_id()
    {
        TextCatalogue.Load(typeof(AppTexts));

        foreach (TextEntry entry in Entries())
        {
            Assert.AreSame(entry, TextCatalogue.Find(entry.Id));
        }
    }

    [TestMethod]
    public void Every_id_is_lower_case_words_joined_by_dots()
    {
        foreach (TextEntry entry in Entries())
        {
            Assert.IsTrue(IdShape().IsMatch(entry.Id), entry.Id);
        }
    }

    [TestMethod]
    public void A_text_that_counts_has_a_plural_or_reads_the_same_for_any_count()
    {
        Assert.AreNotEqual(AppTexts.HuntProblemsCount.FormatCount(1), AppTexts.HuntProblemsCount.FormatCount(2));
        Assert.AreNotEqual(AppTexts.HuntResultsCount.FormatCount(1), AppTexts.HuntResultsCount.FormatCount(2));

        // A run of one step reads "1 step succeeded", never "All 1 steps".
        TextValue[] values = [new("done", 1), new("seconds", 2), new("looks", 1), new("time", "09:00"), new("when", "yesterday")];
        TextEntry[] steps =
        [
            AppTexts.RunsSummaryHalted, AppTexts.RunsSummaryRunning, AppTexts.RunsSummaryDone, AppTexts.RunsSummaryDoneLook, AppTexts.RunsSummaryStopped,
            AppTexts.RunsSummaryToday, AppTexts.RunsSummaryNotToday, AppTexts.RunsHistoryAllDone, AppTexts.RunsHistorySomeDone,
            AppTexts.RunsSummaryPreviewing,
        ];
        foreach (TextEntry entry in steps)
        {
            string one = entry.FormatCount(1, values);
            Assert.IsFalse(one.Contains(" steps", StringComparison.Ordinal) || one.Contains("All ", StringComparison.Ordinal), one);
            StringAssert.Contains(entry.FormatCount(2, values), " steps ", StringComparison.Ordinal, entry.Id);
        }
    }

    private static IEnumerable<TextEntry> Entries() =>
        typeof(AppTexts).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => field.GetValue(null)).OfType<TextEntry>();

    [GeneratedRegex(@"^[a-z]+(\.[a-z]+)*$")]
    private static partial Regex IdShape();
}
