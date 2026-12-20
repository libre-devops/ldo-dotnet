using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

/// <summary>
/// A document as the tests read it: its JSON, as sent, drawn as a line for each block, so that a test
/// can say what a person sees in Jira. Anything other than what the app writes is drawn as a question
/// mark, so that a node out of place fails the test that reads it.
/// </summary>
internal static class Documents
{
    /// <summary>
    /// The outline of a document: "heading 3: text"; "paragraph: text", its bold run in double stars;
    /// "table: [header | cells] row | cells / row | cells", an empty cell drawn as "(empty)".
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>A line for each block.</returns>
    public static string Shape(AdfDocument document)
    {
        using JsonDocument written = JsonDocument.Parse(document.Json());
        return Shape(written.RootElement);
    }

    /// <summary>The outline of a document's JSON, as a request's body holds it.</summary>
    /// <param name="document">The document's JSON.</param>
    /// <returns>A line for each block.</returns>
    public static string Shape(JsonElement document)
    {
        Assert.AreEqual(("doc", 1), (document.GetProperty("type").GetString(), document.GetProperty("version").GetInt32()));
        return string.Join('\n', document.GetProperty("content").EnumerateArray().Select(Block));
    }

    private static string Block(JsonElement block) => block.GetProperty("type").GetString() switch
    {
        "heading" => $"heading {block.GetProperty("attrs").GetProperty("level").GetInt32()}: {Runs(block)}",
        "paragraph" => $"paragraph: {Runs(block)}",
        "table" => $"table: {string.Join(" / ", block.GetProperty("content").EnumerateArray().Select(Row))}",
        _ => "?",
    };

    // A row's cells, the header's in brackets.
    private static string Row(JsonElement row)
    {
        Assert.AreEqual("tableRow", row.GetProperty("type").GetString());
        JsonElement[] cells = [.. row.GetProperty("content").EnumerateArray()];
        string drawn = string.Join(" | ", cells.Select(Cell));
        return cells.All(cell => cell.GetProperty("type").GetString() == "tableHeader") ? $"[{drawn}]" : drawn;
    }

    // A cell holds exactly one paragraph.
    private static string Cell(JsonElement cell)
    {
        JsonElement[] content = [.. cell.GetProperty("content").EnumerateArray()];
        return content is [{ } paragraph] && paragraph.GetProperty("type").GetString() == "paragraph"
            ? Runs(paragraph) is { Length: > 0 } text ? text : "(empty)"
            : "?";
    }

    // A block's text nodes, each with something in it, a bold one in double stars.
    private static string Runs(JsonElement block) => string.Concat(block.GetProperty("content").EnumerateArray().Select(node =>
    {
        string text = node.GetProperty("type").GetString() == "text" ? node.GetProperty("text").GetString() ?? string.Empty : "?";
        Assert.AreNotEqual(0, text.Length, "A text node is never empty.");
        string[] marks = node.TryGetProperty("marks", out JsonElement written) ? [.. written.EnumerateArray().Select(mark => mark.GetProperty("type").GetString() ?? string.Empty)] : [];
        return marks switch
        {
            [] => text,
            ["strong"] => $"**{text}**",
            _ => "?",
        };
    }));
}
