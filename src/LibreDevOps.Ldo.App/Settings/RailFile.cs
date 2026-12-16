using System.Buffers;
using System.Text.Json;
using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// Reads and keeps the rail's layout (the runbooks pinned, the folders, the groups closed) in a
/// small file of the person's own. It is a nicety: a file that cannot be read is an empty layout,
/// and one that cannot be written is not kept, and neither stops the app.
/// </summary>
public static class RailFile
{
    /// <summary>Reads the layout kept, leaving out anything in it that cannot be used.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The layout, or an empty one.</returns>
    public static RailLayout Read(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            using JsonDocument kept = JsonDocument.Parse(file);
            return kept.RootElement.ValueKind == JsonValueKind.Object ? From(kept.RootElement) : RailLayout.Empty;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return RailLayout.Empty;
        }
    }

    /// <summary>Keeps the layout: written to a file of its own, then moved into place.</summary>
    /// <param name="path">The file.</param>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether it was kept.</returns>
    public static bool Keep(string path, RailLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", 1);
            Strings(json, "pinned", layout.Pinned);
            json.WriteStartArray("folders");
            foreach (RailFolder folder in layout.Folders)
            {
                json.WriteStartObject();
                json.WriteString("name", folder.Name);
                Strings(json, "pages", folder.Pages);
                json.WriteEndObject();
            }

            json.WriteEndArray();
            Strings(json, "closed", layout.Closed);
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

    private static RailLayout From(JsonElement root)
    {
        List<RailFolder> folders = [];
        if (root.TryGetProperty("folders", out JsonElement kept) && kept.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement folder in kept.EnumerateArray())
            {
                if (folder.ValueKind == JsonValueKind.Object
                    && folder.TryGetProperty("name", out JsonElement name)
                    && name.ValueKind == JsonValueKind.String
                    && name.GetString() is { } named
                    && RailLayout.IsGoodName(named)
                    && !folders.Any(each => string.Equals(each.Name, named.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    folders.Add(new RailFolder(named.Trim(), Strings(folder, "pages")));
                }
            }
        }

        return new RailLayout(Strings(root, "pinned"), folders, Strings(root, "closed"));
    }

    // The strings of an array, each once, anything else left out.
    private static List<string> Strings(JsonElement parent, string name)
    {
        List<string> found = [];
        if (parent.TryGetProperty(name, out JsonElement array) && array.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in array.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text && !found.Contains(text, StringComparer.Ordinal))
                {
                    found.Add(text);
                }
            }
        }

        return found;
    }

    private static void Strings(Utf8JsonWriter json, string name, IEnumerable<string> values)
    {
        json.WriteStartArray(name);
        foreach (string value in values)
        {
            json.WriteStringValue(value);
        }

        json.WriteEndArray();
    }
}
