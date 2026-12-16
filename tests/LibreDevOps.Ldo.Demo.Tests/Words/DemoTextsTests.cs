using System.Reflection;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo.Words;

namespace LibreDevOps.Ldo.Demo.Tests.Words;

[TestClass]
public sealed class DemoTextsTests
{
    [TestMethod]
    public void Every_text_loads_and_is_found_by_its_id()
    {
        TextCatalogue.Load(typeof(DemoTexts));

        List<TextEntry> entries = [.. typeof(DemoTexts).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => field.GetValue(null)).OfType<TextEntry>()];

        Assert.IsNotEmpty(entries);
        foreach (TextEntry entry in entries)
        {
            Assert.AreSame(entry, TextCatalogue.Find(entry.Id));
            Assert.StartsWith("demo.", entry.Id);
        }
    }
}
