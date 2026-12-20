using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class AdfTextTests
{
    [TestMethod]
    public void A_texts_lines_are_those_with_something_in_them_each_trimmed() =>
        Assert.AreEqual("a|b|c", string.Join('|', AdfText.Lines("  a \r\n\n   \n b\r c ")));

    [TestMethod]
    public void A_document_reads_as_a_line_for_each_paragraph_heading_and_code_block()
    {
        using JsonDocument document = JsonDocument.Parse(/*lang=json,strict*/ """
            {"type":"doc","version":1,"content":[
              {"type":"heading","attrs":{"level":2},"content":[{"type":"text","text":"Daily checks"}]},
              {"type":"paragraph","content":[{"type":"text","text":"Seen by "},{"type":"mention","attrs":{"id":"x","text":"@Ada Fraser"}},{"type":"text","text":" "},{"type":"emoji","attrs":{"shortName":":ok:","text":":ok:"}}]},
              {"type":"bulletList","content":[{"type":"listItem","content":[{"type":"paragraph","content":[{"type":"text","text":"pc-01","marks":[{"type":"strong"}]}]}]}]},
              {"type":"paragraph","content":[{"type":"text","text":"line one"},{"type":"hardBreak"},{"type":"text","text":"see "},{"type":"inlineCard","attrs":{"url":"https://contoso.atlassian.net/browse/OPS-1"}}]},
              {"type":"codeBlock","content":[{"type":"text","text":"DeviceInfo | take 1"}]},
              {"type":"paragraph","content":[{"type":"status","attrs":{"text":"DONE"}},{"type":"mention","attrs":{"id":"y"}}]},
              {"type":"paragraph","content":[]}
            ]}
            """);

        Assert.AreEqual(
            "Daily checks\nSeen by @Ada Fraser :ok:\npc-01\nline one\nsee https://contoso.atlassian.net/browse/OPS-1\nDeviceInfo | take 1\nDONE",
            AdfText.Text(document.RootElement));
    }

    [TestMethod]
    [DataRow("\"just text\"")]
    [DataRow("42")]
    [DataRow("[]")]
    [DataRow("{\"type\":\"doc\"}")]
    public void Something_that_is_not_a_document_has_no_text(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);

        Assert.AreEqual(string.Empty, AdfText.Text(document.RootElement));
    }

    // A table as Jira gives one back: with attributes of its own (a local id, column widths, a
    // cell's colours), which change nothing, and an empty cell, which is no line at all.
    [TestMethod]
    public void A_table_reads_as_a_line_for_each_cell_with_something_in_it_whatever_attributes_jira_adds()
    {
        using JsonDocument document = JsonDocument.Parse(/*lang=json,strict*/ """
            {"type":"doc","version":1,"content":[
              {"type":"paragraph","content":[{"type":"text","text":"Open incidents","marks":[{"type":"strong"}]},{"type":"text","text":": 2 rows"}]},
              {"type":"table","attrs":{"isNumberColumnEnabled":false,"layout":"default","localId":"5f1c","width":760},"content":[
                {"type":"tableRow","content":[
                  {"type":"tableHeader","attrs":{"colwidth":[120]},"content":[{"type":"paragraph","content":[{"type":"text","text":"ID","marks":[{"type":"strong"}]}]}]},
                  {"type":"tableHeader","attrs":{"background":"#f4f5f7"},"content":[{"type":"paragraph","content":[{"type":"text","text":"Owner"}]}]}]},
                {"type":"tableRow","content":[
                  {"type":"tableCell","attrs":{},"content":[{"type":"paragraph","content":[{"type":"text","text":"4127"}]}]},
                  {"type":"tableCell","attrs":{},"content":[{"type":"paragraph","content":[]}]}]},
                {"type":"tableRow","content":[
                  {"type":"tableCell","content":[{"type":"paragraph","content":[{"type":"text","text":" 4126 "}]}]},
                  {"type":"tableCell","content":[{"type":"paragraph","content":[{"type":"text","text":"Avery Quinn"}]}]}]}]},
              {"type":"paragraph","content":[{"type":"text","text":"Checks: 1. Findings: 2."}]}
            ]}
            """);

        Assert.AreEqual("Open incidents: 2 rows\nID\nOwner\n4127\n4126\nAvery Quinn\nChecks: 1. Findings: 2.", AdfText.Text(document.RootElement));
    }
}
