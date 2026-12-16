using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Words;

[TestClass]
public sealed class TextCatalogueTests
{
    [TestMethod]
    public void A_loaded_class_gives_its_entries_by_id()
    {
        TextCatalogue.Load(typeof(Sample));
        TextCatalogue.Load(typeof(Sample));

        Assert.AreSame(Sample.Hello, TextCatalogue.Find("test.catalogue.hello"));
        Assert.Contains(Sample.Bye, TextCatalogue.All);
    }

    [TestMethod]
    public void An_unknown_id_is_an_error_that_names_it()
    {
        KeyNotFoundException error = Assert.ThrowsExactly<KeyNotFoundException>(() => TextCatalogue.Find("test.catalogue.nowhere"));

        StringAssert.Contains(error.Message, "test.catalogue.nowhere", StringComparison.Ordinal);
    }

    [TestMethod]
    public void Two_entries_with_one_id_are_an_error()
    {
        TextCatalogue.Load(typeof(First));

        InvalidOperationException error = Assert.ThrowsExactly<InvalidOperationException>(() => TextCatalogue.Load(typeof(Second)));

        StringAssert.Contains(error.Message, "test.catalogue.twice", StringComparison.Ordinal);
    }

    private static class Sample
    {
        public static readonly TextEntry Hello = new("test.catalogue.hello", "Hello");
        public static readonly TextEntry Bye = new("test.catalogue.bye", "Goodbye");
    }

    private static class First
    {
        public static readonly TextEntry Entry = new("test.catalogue.twice", "One");
    }

    private static class Second
    {
        public static readonly TextEntry Entry = new("test.catalogue.twice", "Two");
    }
}
