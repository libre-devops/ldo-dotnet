using System.Text;
using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class AdfParagraphTests
{
    [TestMethod]
    public void A_bold_start_is_a_strong_text_node_then_the_rest_a_plain_one()
    {
        AdfDocument document = new([new AdfParagraph("Fixes: 1 row", "Fixes".Length)]);

        Assert.AreEqual(
            """{"type":"doc","version":1,"content":[{"type":"paragraph","content":[{"type":"text","text":"Fixes","marks":[{"type":"strong"}]},{"type":"text","text":": 1 row"}]}]}""",
            Encoding.UTF8.GetString(document.Json().Span));
        Assert.AreEqual("Fixes: 1 row", document.Text);
    }

    // A text node is never empty: an empty paragraph has none, one all bold no plain one, and one
    // with no bold no strong one.
    [TestMethod]
    public void A_paragraph_never_has_an_empty_text_node()
    {
        AdfDocument document = new([new AdfParagraph(string.Empty), new AdfParagraph("Fixes", 5), new AdfParagraph("Checks: 1.")]);

        Assert.AreEqual("paragraph: \nparagraph: **Fixes**\nparagraph: Checks: 1.", Documents.Shape(document));
        StringAssert.StartsWith(Encoding.UTF8.GetString(document.Json().Span), """{"type":"doc","version":1,"content":[{"type":"paragraph","content":[]},""", StringComparison.Ordinal);
    }

    [TestMethod]
    public void A_bold_run_past_the_text_or_ending_inside_a_character_is_refused()
    {
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new AdfParagraph("Fixes", 6));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new AdfParagraph("Fixes", -1));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new AdfParagraph("a\uD83D\uDE00b", 2));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new AdfParagraph(null!));
        Assert.AreEqual(3, new AdfParagraph("a\uD83D\uDE00b", 3).Bold);
    }
}
