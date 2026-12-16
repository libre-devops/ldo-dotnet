using System.Reflection;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Tests.Words;

[TestClass]
public sealed partial class AtlassianTextsTests
{
    [TestMethod]
    public void Every_text_loads_beside_the_cores_and_is_found_by_its_id()
    {
        TextCatalogue.Load(typeof(CoreTexts), typeof(AtlassianTexts));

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

    private static IEnumerable<TextEntry> Entries() =>
        typeof(AtlassianTexts).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => field.GetValue(null)).OfType<TextEntry>();

    [GeneratedRegex(@"^[a-z]+(\.[a-z]+)*\z")]
    private static partial Regex IdShape();
}
