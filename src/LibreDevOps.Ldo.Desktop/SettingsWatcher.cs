using System.IO;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>
/// Says when the settings file has changed on disk, once a burst of writes has settled: an
/// editor that saves by writing a new file and renaming it counts. It only tells: reading the
/// file again is the person's choice, so nothing they are typing is lost.
/// </summary>
internal sealed class SettingsWatcher : IDisposable
{
    /// <summary>How long the file must be left alone before a change is told.</summary>
    public static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(400);

    private readonly string name;
    private readonly FileSystemWatcher watcher;
    private readonly ITimer settle;
    private readonly SynchronizationContext? home = SynchronizationContext.Current;

    /// <summary>Starts watching, making the settings folder when it is not there yet.</summary>
    /// <param name="settingsFile">The settings file.</param>
    /// <param name="clock">Tells the time, for the settling.</param>
    public SettingsWatcher(string settingsFile, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrEmpty(settingsFile);
        ArgumentNullException.ThrowIfNull(clock);
        string folder = Path.GetDirectoryName(Path.GetFullPath(settingsFile))!;
        name = Path.GetFileName(settingsFile);
        _ = Directory.CreateDirectory(folder);
        settle = clock.CreateTimer(_ => Tell(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        watcher = new FileSystemWatcher(folder)
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime,
        };
        watcher.Changed += OnFileEvent;
        watcher.Created += OnFileEvent;
        watcher.Deleted += OnFileEvent;
        watcher.Renamed += OnRenamed;
        watcher.EnableRaisingEvents = true;
    }

    /// <summary>Raised on the thread that made the watcher once the settings file has changed and settled.</summary>
    public event EventHandler? Changed;

    /// <inheritdoc />
    public void Dispose()
    {
        watcher.EnableRaisingEvents = false;
        watcher.Dispose();
        settle.Dispose();
    }

    private void OnFileEvent(object sender, FileSystemEventArgs e) => Saw(e.Name);

    // An editor that saves safely writes elsewhere and renames over the file.
    private void OnRenamed(object sender, RenamedEventArgs e)
    {
        Saw(e.Name);
        Saw(e.OldName);
    }

    private void Saw(string? changed)
    {
        if (string.Equals(changed, name, StringComparison.OrdinalIgnoreCase))
        {
            _ = settle.Change(Settle, Timeout.InfiniteTimeSpan);
        }
    }

    private void Tell()
    {
        if (home is null)
        {
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        // Post queues the change for the window's thread and returns at once, so it cannot deadlock.
#pragma warning disable VSTHRD001
        home.Post(_ => Changed?.Invoke(this, EventArgs.Empty), null);
#pragma warning restore VSTHRD001
    }
}
