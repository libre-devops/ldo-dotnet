using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>What the person's own runbooks file held: the runbooks, or why it could not be used.</summary>
/// <param name="Runbooks">The runbooks; none when the file could not be used.</param>
/// <param name="Problem">Why it could not be used, or null.</param>
public sealed record OwnRunbooksRead(IReadOnlyList<RunbookSettings> Runbooks, Problem? Problem);

/// <summary>Where a person's own runbooks are kept: theirs alone, never the team's settings file.</summary>
public interface IOwnRunbooks
{
    /// <summary>Where they are kept, to say so.</summary>
    string Where { get; }

    /// <summary>Reads them.</summary>
    /// <returns>The runbooks, or why they could not be read.</returns>
    OwnRunbooksRead Read();

    /// <summary>Keeps these as all of them.</summary>
    /// <param name="runbooks">Every one of the person's own runbooks.</param>
    /// <returns>Whether they were kept.</returns>
    bool Keep(IReadOnlyList<RunbookSettings> runbooks);
}

/// <summary>
/// The person's own runbooks in a file of theirs, laid out as the settings file's
/// <c>runbooks</c> table, so one can be pasted into a team's file as it is. It is read with the
/// settings file's own rules.
/// </summary>
/// <param name="path">The file.</param>
public sealed class OwnRunbookFile(string path) : IOwnRunbooks
{
    /// <inheritdoc />
    public string Where => path;

    /// <inheritdoc />
    public OwnRunbooksRead Read()
    {
        try
        {
            return new OwnRunbooksRead(RunbookSettings.AllFrom(SettingsFile.Load(path)), null);
        }
        catch (ConfigException broken)
        {
            return new OwnRunbooksRead([], Problem.From(broken));
        }
    }

    /// <inheritdoc />
    public bool Keep(IReadOnlyList<RunbookSettings> runbooks)
    {
        // Written beside it and moved into place, so a file half written is never read.
        string written = path + ".new";
        try
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(written, RunbookJson.Write(runbooks, version: true, copiedFrom: true), new UTF8Encoding(false));
            File.Move(written, path, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

/// <summary>Own runbooks kept in memory only, for the made-up tenant, which never writes to the person's disk.</summary>
public sealed class OwnRunbooksInMemory : IOwnRunbooks
{
    private List<RunbookSettings> kept = [];

    /// <inheritdoc />
    public string Where => "memory";

    /// <summary>Whether keeping them fails, as a full disk would.</summary>
    public bool Fails { get; set; }

    /// <inheritdoc />
    public OwnRunbooksRead Read() => new([.. kept], null);

    /// <inheritdoc />
    public bool Keep(IReadOnlyList<RunbookSettings> runbooks)
    {
        if (Fails)
        {
            return false;
        }

        kept = [.. runbooks];
        return true;
    }
}
