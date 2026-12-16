using System.Buffers;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// Reads and keeps the steps a person turned off, runbook by runbook, in a small file of their own
/// on this computer: the team's runbooks in the settings file are never changed. It is a nicety:
/// a file that cannot be read turns nothing off, and one that cannot be written is not kept.
/// </summary>
public static class TurnedOffFile
{
    /// <summary>The ids of the steps turned off in a runbook.</summary>
    /// <param name="path">The file.</param>
    /// <param name="runbookId">The runbook's id.</param>
    /// <returns>The ids; none when the file cannot be read.</returns>
    public static IReadOnlySet<string> Read(string path, string runbookId)
    {
        HashSet<string> off = new(StringComparer.Ordinal);
        foreach (string id in ReadAll(path).GetValueOrDefault(runbookId) ?? [])
        {
            _ = off.Add(id);
        }

        return off;
    }

    /// <summary>Keeps the steps turned off in a runbook, leaving the other runbooks' as they were: written to a file of its own, then moved into place.</summary>
    /// <param name="path">The file.</param>
    /// <param name="runbookId">The runbook's id.</param>
    /// <param name="off">The ids of its steps turned off.</param>
    /// <returns>Whether it was kept.</returns>
    public static bool Keep(string path, string runbookId, IReadOnlyCollection<string> off)
    {
        ArgumentNullException.ThrowIfNull(off);
        Dictionary<string, IReadOnlyList<string>> all = ReadAll(path);
        all[runbookId] = [.. off.Order(StringComparer.Ordinal)];
        string written = path + ".new";
        try
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllBytes(written, Written(all));
            File.Move(written, path, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static Dictionary<string, IReadOnlyList<string>> ReadAll(string path)
    {
        Dictionary<string, IReadOnlyList<string>> all = new(StringComparer.Ordinal);
        try
        {
            using FileStream file = File.OpenRead(path);
            using JsonDocument kept = JsonDocument.Parse(file);
            if (kept.RootElement.ValueKind == JsonValueKind.Object
                && kept.RootElement.TryGetProperty("runbooks", out JsonElement runbooks)
                && runbooks.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty runbook in runbooks.EnumerateObject())
                {
                    all[runbook.Name] = [.. JsonFields.Items(runbooks, runbook.Name).Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!)];
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            // Nothing turned off.
        }

        return all;
    }

    private static byte[] Written(Dictionary<string, IReadOnlyList<string>> all)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", 1);
            json.WriteStartObject("runbooks");
            foreach ((string runbook, IReadOnlyList<string> off) in all.Where(pair => pair.Value.Count > 0).OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                json.WriteStartArray(runbook);
                foreach (string id in off)
                {
                    json.WriteStringValue(id);
                }

                json.WriteEndArray();
            }

            json.WriteEndObject();
            json.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }
}
