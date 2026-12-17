using System.Buffers;
using System.Globalization;
using System.Text.Json;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// Reads and keeps the shift start in a small file of its own. A file that cannot be read is no
/// shift start, and one that cannot be written lasts until the app closes: neither stops the app.
/// </summary>
public static class ShiftStartFile
{
    /// <summary>Reads the shift start kept.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The shift start; off when the file is missing or not understood.</returns>
    public static ShiftStart Read(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            using JsonDocument kept = JsonDocument.Parse(file);
            JsonElement root = kept.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Text(root, "at") is not { } at || ShiftStart.TimeOf(at) is not { } time)
            {
                return ShiftStart.Off;
            }

            DateOnly? done = Text(root, "done") is { } day && DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsed) ? parsed : null;
            return new ShiftStart(Text(root, "runbook") is { Length: > 0 } page ? page : null, time, done);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return ShiftStart.Off;
        }
    }

    /// <summary>Keeps the shift start: written to a file of its own, then moved into place.</summary>
    /// <param name="path">The file.</param>
    /// <param name="shift">The shift start.</param>
    /// <returns>Whether it was kept.</returns>
    public static bool Keep(string path, ShiftStart shift)
    {
        ArgumentNullException.ThrowIfNull(shift);
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", 1);
            if (shift.Page is { } page)
            {
                json.WriteString("runbook", page);
            }

            json.WriteString("at", shift.AtText);
            if (shift.Done is { } done)
            {
                json.WriteString("done", done.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }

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

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
