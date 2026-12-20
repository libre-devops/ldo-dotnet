using System.Buffers;
using System.Globalization;
using System.Text.Json;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// Reads and keeps the scheduled runbooks in a small file of their own, a list a person can read:
/// each schedule's runbook id, its time, its days by name, the day it last ran and the first day it
/// may run. A file that cannot be read is no schedules, and one that cannot be written lasts until
/// the app closes: neither stops the app.
/// </summary>
/// <remarks>
/// Until the file is first written, the single shift start an earlier version kept is read as the
/// first schedule, on every day of the week as it ran then. That file is never written or deleted,
/// so going back to that version still finds it.
/// </remarks>
public static class ScheduleFile
{
    private const string DayShape = "yyyy-MM-dd";

    // The days by the names the file writes, Monday first.
    private static readonly (string Name, ScheduleDays Day)[] Names =
    [
        ("mon", ScheduleDays.Monday), ("tue", ScheduleDays.Tuesday), ("wed", ScheduleDays.Wednesday), ("thu", ScheduleDays.Thursday),
        ("fri", ScheduleDays.Friday), ("sat", ScheduleDays.Saturday), ("sun", ScheduleDays.Sunday),
    ];

    /// <summary>Reads the schedules kept, or the earlier shift start while there are none kept yet.</summary>
    /// <param name="path">The file.</param>
    /// <param name="shiftStart">The earlier version's shift start file, read only when the file is missing; none when null.</param>
    /// <returns>The schedules: none when the file is not understood, and an entry not understood is left out.</returns>
    public static IReadOnlyList<Schedule> Read(string path, string? shiftStart = null)
    {
        if (!File.Exists(path))
        {
            return shiftStart is null ? [] : ReadShiftStart(shiftStart);
        }

        return Parsed(path, root => root.ValueKind == JsonValueKind.Object && root.TryGetProperty("schedules", out JsonElement list) && list.ValueKind == JsonValueKind.Array
            ? [.. list.EnumerateArray().Select(Entry).OfType<Schedule>()]
            : []);
    }

    /// <summary>Keeps the schedules: written to a file of its own, then moved into place.</summary>
    /// <param name="path">The file.</param>
    /// <param name="schedules">The schedules.</param>
    /// <returns>Whether they were kept.</returns>
    public static bool Keep(string path, IReadOnlyList<Schedule> schedules)
    {
        ArgumentNullException.ThrowIfNull(schedules);
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", 1);
            json.WriteStartArray("schedules");
            foreach (Schedule schedule in schedules)
            {
                Write(json, schedule);
            }

            json.WriteEndArray();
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

    private static void Write(Utf8JsonWriter json, Schedule schedule)
    {
        json.WriteStartObject();
        json.WriteString("runbook", schedule.Runbook);
        json.WriteString("at", schedule.AtText);
        json.WriteStartArray("days");
        foreach ((string name, ScheduleDays day) in Names.Where(each => (schedule.Days & each.Day) != ScheduleDays.None))
        {
            json.WriteStringValue(name);
        }

        json.WriteEndArray();
        if (schedule.Done is { } done)
        {
            json.WriteString("done", done.ToString(DayShape, CultureInfo.InvariantCulture));
        }

        if (schedule.Starts is { } starts)
        {
            json.WriteString("starts", starts.ToString(DayShape, CultureInfo.InvariantCulture));
        }

        json.WriteEndObject();
    }

    // One schedule, or null when it lacks a runbook, a time or a day.
    private static Schedule? Entry(JsonElement entry)
    {
        if (entry.ValueKind != JsonValueKind.Object || Text(entry, "runbook") is not { Length: > 0 } runbook || Text(entry, "at") is not { } at || Schedule.TimeOf(at) is not { } time)
        {
            return null;
        }

        ScheduleDays days = entry.TryGetProperty("days", out JsonElement list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray()
                .Where(day => day.ValueKind == JsonValueKind.String)
                .Aggregate(ScheduleDays.None, (all, day) => all | Names.FirstOrDefault(each => each.Name == day.GetString()).Day)
            : ScheduleDays.None;
        return days == ScheduleDays.None ? null : new Schedule(runbook, time, days, Day(entry, "done"), Day(entry, "starts"));
    }

    // The earlier version's one shift start: its runbook by its page's id (runs/ and the runbook's),
    // run every day; off, or not understood, is no schedule.
    private static IReadOnlyList<Schedule> ReadShiftStart(string path) =>
        Parsed(path, root =>
        {
            if (root.ValueKind != JsonValueKind.Object || Text(root, "runbook") is not { Length: > 0 } page || Text(root, "at") is not { } at || Schedule.TimeOf(at) is not { } time)
            {
                return [];
            }

            string pages = RunbookPageViewModel.IdFor(string.Empty);
            string runbook = page.StartsWith(pages, StringComparison.Ordinal) ? page[pages.Length..] : page;
            return runbook.Length == 0 ? [] : [new Schedule(runbook, time, ScheduleDays.EveryDay, Day(root, "done"))];
        });

    private static IReadOnlyList<Schedule> Parsed(string path, Func<JsonElement, IReadOnlyList<Schedule>> read)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            using JsonDocument kept = JsonDocument.Parse(file);
            return read(kept.RootElement);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    private static DateOnly? Day(JsonElement root, string name) =>
        Text(root, name) is { } day && DateOnly.TryParseExact(day, DayShape, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsed) ? parsed : null;

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
