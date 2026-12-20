using System.Text;
using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class AdfHeadingTests
{
    [TestMethod]
    public void A_heading_has_its_level_and_its_text()
    {
        AdfDocument document = new([new AdfHeading("Daily, 2026-12-16", 3)]);

        Assert.AreEqual(
            """{"type":"doc","version":1,"content":[{"type":"heading","attrs":{"level":3},"content":[{"type":"text","text":"Daily, 2026-12-16"}]}]}""",
            Encoding.UTF8.GetString(document.Json().Span));
        Assert.AreEqual("Daily, 2026-12-16", document.Text);
    }

    [TestMethod]
    public void An_empty_heading_has_no_text_node_and_no_text() =>
        Assert.AreEqual(("heading 1: ", string.Empty), (Documents.Shape(new AdfDocument([new AdfHeading(string.Empty, 1)])), new AdfDocument([new AdfHeading(string.Empty, 1)]).Text));

    [TestMethod]
    [DataRow(0)]
    [DataRow(7)]
    public void A_level_outside_one_to_six_is_refused(int level) =>
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new AdfHeading("Daily", level));

    [TestMethod]
    public void It_takes_no_null_text() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new AdfHeading(null!, 3));
}
