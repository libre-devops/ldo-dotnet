using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class AdfDocumentTests
{
    // Values a tenant could give, each odd in its own way: markup of every kind Jira knows, quotes
    // and slashes, spaces that are not spaces, a character outside the Basic Multilingual Plane, and
    // letters written right to left.
    private static readonly string[] Odd =
    [
        "pc-01",
        "[link|https://contoso.example] [text](https://contoso.example) <a href=\"https://contoso.example\">x</a>",
        "@Avery Quinn [~accountid:712020:aaaaaaaa] :) (y) *bold* _em_ {code}x{code} {noformat} h1. not a heading",
        "\"quoted\" 'single' back\\slash /slash & < > ; | ||",
        "non\u00A0breaking\u2007figure\u202Fnarrow zero\u200Bwidth",
        "emoji \uD83D\uDE00 and \u0645\u0631\u062D\u0628\u0627 \u202Eright to left\u202C",
        "C:\\Windows\\System32\\cmd.exe /c \"powershell -enc SQBFAFgA\"",
        "{\"key\":\"value\",\"list\":[1,2,3]}",
    ];

    [TestMethod]
    public void A_text_is_a_paragraph_for_each_line_with_something_in_it_and_reads_back_the_same()
    {
        AdfDocument document = AdfDocument.Paragraphs(" first \r\n\n second ");

        Assert.AreEqual("paragraph: first\nparagraph: second", Documents.Shape(document));
        Assert.AreEqual("first\nsecond", document.Text);
        Assert.AreEqual(
            """{"type":"doc","version":1,"content":[{"type":"paragraph","content":[{"type":"text","text":"first"}]},{"type":"paragraph","content":[{"type":"text","text":"second"}]}]}""",
            Encoding.UTF8.GetString(document.Json().Span));
    }

    [TestMethod]
    public void A_document_with_nothing_in_it_has_no_text_and_no_content()
    {
        Assert.AreEqual(string.Empty, AdfDocument.Empty.Text);
        Assert.AreEqual(string.Empty, AdfDocument.Paragraphs(" \n\t\n").Text);
        Assert.AreEqual("""{"type":"doc","version":1,"content":[]}""", Encoding.UTF8.GetString(AdfDocument.Empty.Json().Span));
    }

    // A record's shape: the person's text, a heading, a check with its name in bold, its rows as a
    // table with an empty cell, and the totals. The text is a line for each paragraph, the heading
    // and each cell with something in it.
    [TestMethod]
    public void Its_text_is_a_line_for_each_paragraph_heading_and_table_cell_with_something_in_it()
    {
        AdfDocument document = new(
        [
            new AdfParagraph("Checked by the night shift."),
            new AdfHeading("Daily checks, 2026-12-20", 3),
            new AdfParagraph("Open incidents: 2 rows", "Open incidents".Length),
            new AdfTable(["ID", "Owner"], [["4127", string.Empty], ["4126", "Avery Quinn"]]),
            new AdfParagraph("Checks: 1. Findings: 2."),
        ]);

        Assert.AreEqual(
            "paragraph: Checked by the night shift.\nheading 3: Daily checks, 2026-12-20\nparagraph: **Open incidents**: 2 rows\ntable: [ID | Owner] / 4127 | (empty) / 4126 | Avery Quinn\nparagraph: Checks: 1. Findings: 2.",
            Documents.Shape(document));
        Assert.AreEqual("Checked by the night shift.\nDaily checks, 2026-12-20\nOpen incidents: 2 rows\nID\nOwner\n4127\n4126\nAvery Quinn\nChecks: 1. Findings: 2.", document.Text);
    }

    // What is sent reads back as exactly the text compared: the text is read from the JSON written,
    // whatever its values hold.
    [TestMethod]
    public void Whatever_it_holds_it_reads_back_from_its_json_as_its_text()
    {
        foreach (string value in Odd)
        {
            string[] row = [value, string.Empty, $"  {value}  ", new string('v', 300)];
            AdfDocument document = new([new AdfHeading(value, 3), new AdfParagraph($"{value}: {value}", value.Length), new AdfTable([value, "Empty", "Spaced", "Long"], [row, row]), new AdfParagraph(value)]);

            using JsonDocument written = JsonDocument.Parse(document.Json());

            Assert.AreEqual(document.Text, AdfText.Text(written.RootElement), value);
            Assert.AreEqual(value, document.Text.Split('\n')[0], value);
        }
    }

    // The writer gives half a character as the replacement character, and the text says so too:
    // what Jira gives back is compared with what was sent, not with what was asked for.
    [TestMethod]
    public void Half_a_character_is_sent_as_the_replacement_character_and_its_text_says_the_same()
    {
        AdfDocument document = new([new AdfParagraph("pc-01 \uD83D")]);

        Assert.AreEqual("pc-01 \uFFFD", document.Text);
        StringAssert.Contains(Encoding.UTF8.GetString(document.Json().Span), "pc-01 \\uFFFD", StringComparison.Ordinal);
    }

    [TestMethod]
    public void The_same_blocks_always_give_the_same_document()
    {
        AdfBlock[] blocks = [new AdfHeading("Daily", 3), new AdfParagraph("Fixes: 1 row", 5), new AdfTable(["DeviceName"], [["pc-01"]])];

        Assert.AreEqual(Encoding.UTF8.GetString(new AdfDocument(blocks).Json().Span), Encoding.UTF8.GetString(new AdfDocument(blocks).Json().Span));
        Assert.AreEqual(new AdfDocument(blocks).Text, new AdfDocument(blocks).Text);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new AdfDocument(null!));
        _ = Assert.ThrowsExactly<ArgumentException>(() => new AdfDocument([null!]));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => AdfDocument.Paragraphs(null!));
    }
}
