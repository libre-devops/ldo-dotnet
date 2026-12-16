using System.Reflection;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Words;

[TestClass]
public sealed class CoreTextsTests
{
    [TestMethod]
    public void Every_text_loads_and_is_found_by_its_id()
    {
        TextCatalogue.Load(typeof(CoreTexts));

        List<TextEntry> entries = [.. typeof(CoreTexts).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => field.GetValue(null)).OfType<TextEntry>()];

        Assert.IsGreaterThan(30, entries.Count);
        foreach (TextEntry entry in entries)
        {
            Assert.AreSame(entry, TextCatalogue.Find(entry.Id));
        }
    }
}
