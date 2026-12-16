using System.Buffers;
using System.Text.Json;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// Reads and keeps how the app looks for this person (its zoom), in a small file of its own. It
/// is a nicety: a file that cannot be read is the actual size, and one that cannot be written is
/// not kept, and neither stops the app.
/// </summary>
public static class LookFile
{
    /// <summary>Reads the zoom kept, or 1 for the actual size.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The zoom.</returns>
    public static double ReadZoom(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            using JsonDocument look = JsonDocument.Parse(file);
            return look.RootElement.ValueKind == JsonValueKind.Object
                && look.RootElement.TryGetProperty("zoom", out JsonElement zoom)
                && zoom.ValueKind == JsonValueKind.Number
                && zoom.TryGetDouble(out double level) ? level : 1.0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return 1.0;
        }
    }

    /// <summary>Keeps the zoom: written to a file of its own, then moved into place.</summary>
    /// <param name="path">The file.</param>
    /// <param name="zoom">The zoom.</param>
    /// <returns>Whether it was kept.</returns>
    public static bool KeepZoom(string path, double zoom)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", 1);
            json.WriteNumber("zoom", zoom);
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
