using System.Buffers;
using System.Text.Json;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// Reads and keeps how the app looks for this person (its zoom, theme, colours, fonts, text size and the time zone times are shown in), in
/// a small file of its own. It is a nicety: a file that cannot be read is the app's own look, one
/// that cannot be written is not kept, and neither stops the app.
/// </summary>
public static class LookFile
{
    /// <summary>Reads the look kept. Anything missing or not understood is the app's own.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The look.</returns>
    public static Look Read(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            using JsonDocument kept = JsonDocument.Parse(file);
            return kept.RootElement.ValueKind == JsonValueKind.Object ? From(kept.RootElement) : new Look();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Look();
        }
    }

    /// <summary>Keeps the look: written to a file of its own, then moved into place.</summary>
    /// <param name="path">The file.</param>
    /// <param name="look">The look.</param>
    /// <returns>Whether it was kept.</returns>
    public static bool Keep(string path, Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", 3);
            json.WriteNumber("zoom", look.Zoom);
            json.WriteString("theme", Look.Word(look.Theme));
            json.WriteString("code", Look.Word(look.Code));
            json.WriteString("times", Look.Word(look.Times));
            Write(json, "text_font", look.TextFont);
            Write(json, "code_font", look.CodeFont);
            if (look.TextSize is int size)
            {
                json.WriteNumber("text_size", size);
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

    // Version 1 kept only the zoom, and version 2 no time zone, so every other part may be missing.
    private static Look From(JsonElement kept)
    {
        Look look = new();
        if (kept.TryGetProperty("zoom", out JsonElement zoom) && zoom.ValueKind == JsonValueKind.Number && zoom.TryGetDouble(out double level))
        {
            look = look with { Zoom = level };
        }

        if (Word(kept, "theme") is { } theme && Look.ThemeFrom(theme) is { } chosen)
        {
            look = look with { Theme = chosen };
        }

        if (Word(kept, "code") is { } code && Look.CodeFrom(code) is { } colours)
        {
            look = look with { Code = colours };
        }

        if (Word(kept, "times") is { } times && Look.TimesFrom(times) is { } zone)
        {
            look = look with { Times = zone };
        }

        return look with
        {
            TextFont = Word(kept, "text_font") is { Length: > 0 } text ? text : null,
            CodeFont = Word(kept, "code_font") is { Length: > 0 } mono ? mono : null,
            TextSize = kept.TryGetProperty("text_size", out JsonElement size) && size.ValueKind == JsonValueKind.Number && size.TryGetInt32(out int percent) ? percent : null,
        };
    }

    // A font is kept only when one is chosen: none written is the app's own.
    private static void Write(Utf8JsonWriter json, string name, string? value)
    {
        if (value is not null)
        {
            json.WriteString(name, value);
        }
    }

    private static string? Word(JsonElement kept, string name) =>
        kept.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
