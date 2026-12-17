using System.Buffers;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// The runs of each runbook, newest first, so a page can say when its checks last ran and how they ended. A runbook's
/// runs are kept in a file of their own, the last <see cref="Keep" /> of them.
/// </summary>
/// <param name="folder">Where the files go, or null to keep the runs in memory only (the demo, tests).</param>
public sealed partial class RunHistory(string? folder) : IDisposable
{
    /// <summary>How many runs of a runbook are kept.</summary>
    public const int Keep = 30;

    private const int Version = 1;

    private readonly Dictionary<string, IReadOnlyList<RunRecord>> memory = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim gate = new(1, 1);

    /// <summary>Reads a runbook's runs. A file that cannot be read counts as no runs: the history is never worth failing a page for.</summary>
    /// <param name="runbookId">The runbook's id.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The runs, newest first.</returns>
    public async Task<IReadOnlyList<RunRecord>> ReadAsync(string runbookId, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadKeptAsync(runbookId, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Adds a run, keeping the newest <see cref="Keep" />.</summary>
    /// <param name="run">The run.</param>
    /// <param name="cancellationToken">Stops the writing.</param>
    /// <returns>The runbook's runs, newest first, with this one.</returns>
    public async Task<IReadOnlyList<RunRecord>> AddAsync(RunRecord run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<RunRecord> before = await ReadKeptAsync(run.RunbookId, cancellationToken).ConfigureAwait(false);
            RunRecord[] runs = [run, .. before.Take(Keep - 1)];
            string? path = PathOf(run.RunbookId);
            if (path is null)
            {
                memory[run.RunbookId] = runs;
                return runs;
            }

            _ = Directory.CreateDirectory(folder!);

            // Written beside it, then moved into place, so a reader never sees half a history.
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            await File.WriteAllBytesAsync(temporary, Written(runs), cancellationToken).ConfigureAwait(false);
            File.Move(temporary, path, overwrite: true);
            return runs;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => gate.Dispose();

    private async Task<IReadOnlyList<RunRecord>> ReadKeptAsync(string runbookId, CancellationToken cancellationToken)
    {
        string? path = PathOf(runbookId);
        if (path is null)
        {
            return memory.TryGetValue(runbookId, out IReadOnlyList<RunRecord>? kept) ? kept : [];
        }

        try
        {
            // Read as a stream, which skips the byte order mark an editor may have put at the start.
            FileStream stream = File.OpenRead(path);
            await using (stream.ConfigureAwait(false))
            {
                using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
                return Read(runbookId, document.RootElement);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    // A run with no start, or a step with no id or a state not known, is left out: the rest of
    // the file still counts.
    private static List<RunRecord> Read(string runbookId, JsonElement root) =>
        [.. JsonFields.Items(root, "runs").Select(item => RunOf(runbookId, item)).OfType<RunRecord>().Take(Keep)];

    private static RunRecord? RunOf(string runbookId, JsonElement item) =>
        JsonFields.When(item, "started") is DateTimeOffset started
            ? new RunRecord(runbookId, started, Seconds(item), JsonFields.Flag(item, "again") == true, [.. JsonFields.Items(item, "steps").Select(StepOf).OfType<StepRecord>()])
            : null;

    private static StepRecord? StepOf(JsonElement step) =>
        JsonFields.Text(step, "id") is { Length: > 0 } id && Enum.TryParse(JsonFields.Text(step, "state"), ignoreCase: true, out StepState state)
            ? new StepRecord(id, state, Optional(step, "summary"), Optional(step, "problem"), Seconds(step), JsonFields.Flag(step, "attention") == true)
            : null;

    private static string? Optional(JsonElement item, string name) => JsonFields.Text(item, name) is { Length: > 0 } text ? text : null;

    private static TimeSpan Seconds(JsonElement item) =>
        JsonFields.Number(item, "took_seconds") is double seconds && seconds >= 0 && seconds < TimeSpan.MaxValue.TotalSeconds
            ? TimeSpan.FromSeconds(seconds)
            : TimeSpan.Zero;

    private static byte[] Written(IReadOnlyList<RunRecord> runs)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", Version);
            json.WriteStartArray("runs");
            foreach (RunRecord run in runs)
            {
                json.WriteStartObject();
                json.WriteString("started", run.Started.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
                json.WriteNumber("took_seconds", Math.Round(run.Took.TotalSeconds, 3));
                json.WriteBoolean("again", run.Again);
                json.WriteStartArray("steps");
                foreach (StepRecord step in run.Steps)
                {
                    json.WriteStartObject();
                    json.WriteString("id", step.StepId);
                    json.WriteString("state", Word(step.State));
                    WriteOptional(json, "summary", step.Summary);
                    WriteOptional(json, "problem", step.Problem);
                    json.WriteNumber("took_seconds", Math.Round(step.Took.TotalSeconds, 3));
                    if (step.NeedsAttention)
                    {
                        json.WriteBoolean("attention", true);
                    }

                    json.WriteEndObject();
                }

                json.WriteEndArray();
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }

    // Written as words of the file's own, so renaming a state in the code never changes the file.
    private static string Word(StepState state) => state switch
    {
        StepState.Succeeded => "succeeded",
        StepState.Failed => "failed",
        StepState.Skipped => "skipped",
        StepState.Stopped => "stopped",
        StepState.Running => "running",
        StepState.Waiting => "waiting",
        StepState.TurnedOff => "turnedoff",
        StepState.NotNeeded => "notneeded",
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Not a step state."),
    };

    private static void WriteOptional(Utf8JsonWriter json, string name, string? text)
    {
        if (text is not null)
        {
            json.WriteString(name, text);
        }
    }

    // A runbook's id becomes a file's name: only the shape the settings file allows is let through.
    private string? PathOf(string runbookId)
    {
        if (!IdShape().IsMatch(runbookId))
        {
            throw new ArgumentException($"A runbook's id is lower case letters, digits and hyphens, not {runbookId}.", nameof(runbookId));
        }

        return folder is null ? null : Path.Join(folder, runbookId + ".json");
    }

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9-]{0,63}\z")]
    private static partial Regex IdShape();
}
