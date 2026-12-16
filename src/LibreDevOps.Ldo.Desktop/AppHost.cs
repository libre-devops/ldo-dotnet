using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>
/// Holds the app as composed from the settings file, and composes it again when the person asks
/// for the file to be read again: on the profile they were on, started if the old one was.
/// </summary>
internal sealed class AppHost : IDisposable
{
    private readonly Func<Func<string?>, ComposedApp> compose;

    // An app replaced by a reload is kept until the end: a read still under way on it finishes
    // on a network that is still there.
    private readonly List<ComposedApp> retired = [];

    // Whether the settings file has changed since the app was composed from it.
    private bool fileChanged;

    /// <summary>Composes the app.</summary>
    /// <param name="compose">Composes it, given what its reload command calls.</param>
    public AppHost(Func<Func<string?>, ComposedApp> compose)
    {
        this.compose = compose;
        Current = compose(Reload);
        Current.ShellChanged += OnShellChanged;
    }

    /// <summary>The app as composed now.</summary>
    public ComposedApp Current { get; private set; }

    /// <summary>The frame on show.</summary>
    public ShellViewModel Shell => Current.Shell;

    /// <summary>Raised when <see cref="Shell" /> is another frame: a switch of profile, or a reload.</summary>
    public event EventHandler? ShellChanged;

    /// <summary>Says the settings file has changed on disk, on every frame until it is read again.</summary>
    public void SettingsFileChanged()
    {
        fileChanged = true;
        Shell.SettingsChanged = true;
    }

    /// <summary>Reads the settings file again and opens the app on it.</summary>
    /// <returns>Null once read again, or why it was not.</returns>
    public string? Reload()
    {
        if (Current.Busy() is { } reason)
        {
            return reason;
        }

        ComposedApp before = Current;
        ComposedApp next = compose(Reload);
        if (before.ProfileName is { } name && next.HasProfile(name))
        {
            _ = next.SwitchTo(name);
            Carry(before.Shell, next.Shell);
        }

        before.ShellChanged -= OnShellChanged;
        before.Retire();
        retired.Add(before);
        Current = next;
        Current.ShellChanged += OnShellChanged;
        fileChanged = false;
        ShellChanged?.Invoke(this, EventArgs.Empty);
        next.Shell.Toasts.Show(new ToastEventArgs(AppTexts.SettingsReloaded.Format()));
        if (before.Started)
        {
            next.Start();
        }

        return null;
    }

    // The same profile opens on the page that was on show, with the hunt that was being typed.
    private static void Carry(ShellViewModel from, ShellViewModel to)
    {
        if (to.Pages.FirstOrDefault(page => page.Id == from.CurrentPage.Id) is { } same)
        {
            to.CurrentPage = same;
        }

        if (from.Pages.OfType<HuntPageViewModel>().FirstOrDefault() is { } typed && to.Pages.OfType<HuntPageViewModel>().FirstOrDefault() is { } fresh)
        {
            fresh.Query = typed.Query;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Current.Dispose();
        foreach (ComposedApp old in retired)
        {
            old.Dispose();
        }
    }

    // A switch of profile brings a frame that says so too, if the file has changed.
    private void OnShellChanged(object? sender, EventArgs e)
    {
        Shell.SettingsChanged = fileChanged;
        ShellChanged?.Invoke(this, e);
    }
}
