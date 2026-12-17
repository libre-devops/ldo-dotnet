using System.Buffers;
using System.Text.Json;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// Reads and keeps whether this person turned on Microsoft's KQL parser, in a small file of its own.
/// A file that cannot be read leaves it off, and one that cannot be written is not kept: neither
/// stops the app.
/// </summary>
public static class KqlParserFile
{
    /// <summary>Reads the choice kept.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Whether the parser was turned on; off when the file is missing or not understood.</returns>
    public static bool Read(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            using JsonDocument kept = JsonDocument.Parse(file);
            return kept.RootElement.ValueKind == JsonValueKind.Object
                && kept.RootElement.TryGetProperty("microsoft_kql_parser", out JsonElement on)
                && on.ValueKind == JsonValueKind.True;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return false;
        }
    }

    /// <summary>Keeps the choice: written to a file of its own, then moved into place.</summary>
    /// <param name="path">The file.</param>
    /// <param name="on">Whether the parser is on.</param>
    /// <returns>Whether it was kept.</returns>
    public static bool Keep(string path, bool on)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", 1);
            json.WriteBoolean("microsoft_kql_parser", on);
            json.WriteEndObject();
        }

        string written = path + ".new";
        try
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllBytes(written, buffer.WrittenSpan.ToArray());
            File.Move(written, path, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
