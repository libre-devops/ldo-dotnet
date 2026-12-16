using System.IO;

namespace LibreDevOps.Ldo.Desktop.Tests;

[TestClass]
public sealed class SettingsWatcherTests : IDisposable
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-watch-{Guid.NewGuid():N}", "settings");

    private string File => Path.Join(folder, "settings.json");

    public void Dispose()
    {
        string root = Path.GetDirectoryName(folder)!;
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void A_burst_of_writes_to_the_settings_file_is_told_once_it_settles_and_the_folder_is_made()
    {
        using SettingsWatcher watcher = new(File, TimeProvider.System);
        Assert.IsTrue(Directory.Exists(folder));
        using SemaphoreSlim told = new(0);
        int count = 0;
        watcher.Changed += (_, _) =>
        {
            _ = Interlocked.Increment(ref count);
            _ = told.Release();
        };

        System.IO.File.WriteAllText(File, "{}");
        System.IO.File.WriteAllText(File, """{"microsoft":{}}""");

        Assert.IsTrue(told.Wait(Wait));
        Thread.Sleep(SettingsWatcher.Settle * 3);
        Assert.AreEqual(1, Volatile.Read(ref count));
    }

    [TestMethod]
    public void A_save_that_renames_a_new_file_over_it_counts_and_another_file_in_the_folder_does_not()
    {
        _ = Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(File, "{}");
        using SettingsWatcher watcher = new(File, TimeProvider.System);
        using SemaphoreSlim told = new(0);
        watcher.Changed += (_, _) => told.Release();

        System.IO.File.WriteAllText(Path.Join(folder, "notes.txt"), "not the settings");
        Assert.IsFalse(told.Wait(SettingsWatcher.Settle * 3));

        string saved = Path.Join(folder, "settings.json.tmp");
        System.IO.File.WriteAllText(saved, """{"microsoft":{}}""");
        System.IO.File.Move(saved, File, overwrite: true);
        Assert.IsTrue(told.Wait(Wait));
    }
}
