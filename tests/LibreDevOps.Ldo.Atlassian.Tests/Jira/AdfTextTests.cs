using System.Buffers;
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

    [TestMethod]
    public void A_text_is_written_as_a_paragraph_a_line_and_reads_back_the_same()
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            AdfText.Write(json, "body", " first \n\n second ");
            json.WriteEndObject();
        }

        using JsonDocument written = JsonDocument.Parse(buffer.WrittenMemory);
        JsonElement body = written.RootElement.GetProperty("body");

        Assert.AreEqual(("doc", 1, 2), (body.GetProperty("type").GetString(), body.GetProperty("version").GetInt32(), body.GetProperty("content").GetArrayLength()));
        Assert.AreEqual("paragraph", body.GetProperty("content")[0].GetProperty("type").GetString());
        Assert.AreEqual("first\nsecond", AdfText.Text(body));
    }
}
