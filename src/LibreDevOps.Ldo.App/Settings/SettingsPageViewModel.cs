using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>The Settings page: the zoom, the keys the app answers to, and what the app is.</summary>
public sealed partial class SettingsPageViewModel : PageViewModel
{
    private readonly Func<string, bool> copy;

    /// <summary>Makes the page.</summary>
    /// <param name="zoom">The zoom, shared by every frame.</param>
    /// <param name="version">The app's version.</param>
    /// <param name="settingsFile">Where the settings file is, or null in the demo.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public SettingsPageViewModel(ZoomViewModel zoom, string version, string? settingsFile, Func<string, bool> copy)
        : base("settings", AppTexts.SettingsName.Format())
    {
        Zoom = zoom ?? throw new ArgumentNullException(nameof(zoom));
        this.copy = copy ?? throw new ArgumentNullException(nameof(copy));
        VersionText = AppTexts.SettingsVersion.Format(new TextValue("version", version));
        RuntimeText = AppTexts.SettingsRuntime.Format(new TextValue("runtime", RuntimeInformation.FrameworkDescription), new TextValue("os", RuntimeInformation.OSDescription));
        SettingsFileText = settingsFile ?? AppTexts.SettingsFileNone.Format();
    }

    /// <summary>The zoom.</summary>
    public ZoomViewModel Zoom { get; }

    /// <summary>The keys the app answers to.</summary>
    public IReadOnlyList<Shortcut> Shortcuts { get; } =
    [
        new("Ctrl+K", AppTexts.KeysPalette.Format()),
        new("Ctrl+P", AppTexts.KeysProfiles.Format()),
        new("Ctrl+=", AppTexts.KeysZoomIn.Format()),
        new("Ctrl+-", AppTexts.KeysZoomOut.Format()),
        new("Ctrl+0", AppTexts.KeysZoomReset.Format()),
        new("Ctrl+Enter", AppTexts.KeysHuntRun.Format()),
        new("Ctrl+1, Ctrl+2, Ctrl+3", AppTexts.KeysPimTabs.Format()),
        new("Ctrl+F", AppTexts.KeysPimFilter.Format()),
        new("Esc", AppTexts.KeysEscape.Format()),
    ];

    /// <summary>The app's name and version.</summary>
    public string VersionText { get; }

    /// <summary>What it runs on.</summary>
    public string RuntimeText { get; }

    /// <summary>Where the settings file is.</summary>
    public string SettingsFileText { get; }

    /// <summary>Whether the last copy worked, or nothing.</summary>
    [ObservableProperty]
    public partial string CopiedText { get; private set; } = string.Empty;

    [RelayCommand]
    private void CopyAbout() =>
        CopiedText = (copy(string.Join(Environment.NewLine, VersionText, RuntimeText)) ? AppTexts.SettingsCopied : AppTexts.SettingsCopyFailed).Format();
}
