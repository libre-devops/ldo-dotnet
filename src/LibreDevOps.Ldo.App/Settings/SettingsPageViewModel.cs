using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>The Settings page: the zoom, the theme, the keys the app answers to, and what the app is.</summary>
public sealed partial class SettingsPageViewModel : PageViewModel
{
    /// <inheritdoc />
    public override RailPlace Place => RailPlace.App;

    private readonly Func<string, bool> copy;

    /// <summary>Makes the page.</summary>
    /// <param name="zoom">The zoom, shared by every frame.</param>
    /// <param name="version">The app's version.</param>
    /// <param name="settingsFile">Where the settings file is, or null in the demo.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    /// <param name="appearance">The theme and the code's colours; Windows' own and the app's when null.</param>
    /// <param name="kql">The switch for Microsoft's KQL parser; off, and with no licence to show, when null.</param>
    /// <param name="schedules">The scheduled runbooks; the part is not shown when null.</param>
    /// <param name="times">The time zone times are shown in; the choice is not shown when null.</param>
    public SettingsPageViewModel(ZoomViewModel zoom, string version, string? settingsFile, Func<string, bool> copy, AppearanceViewModel? appearance = null, KqlParserViewModel? kql = null, SchedulesViewModel? schedules = null, TimesViewModel? times = null)
        : base("settings", AppTexts.SettingsName.Format())
    {
        Zoom = zoom ?? throw new ArgumentNullException(nameof(zoom));
        Appearance = appearance ?? new AppearanceViewModel();
        Kql = kql ?? new KqlParserViewModel(new KqlChecks(), () => null);
        this.copy = copy ?? throw new ArgumentNullException(nameof(copy));
        VersionText = AppTexts.SettingsVersion.Format(new TextValue("version", version));
        RuntimeText = AppTexts.SettingsRuntime.Format(new TextValue("runtime", RuntimeInformation.FrameworkDescription), new TextValue("os", RuntimeInformation.OSDescription));
        SettingsFileText = settingsFile ?? AppTexts.SettingsFileNone.Format();
        Schedules = schedules;
        Times = times;

        // The runbooks offered are those there are when the page is shown.
        PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(IsShown) && IsShown)
            {
                Schedules?.Refresh();
            }
        };
    }

    /// <summary>The scheduled runbooks, or null when there are none to set.</summary>
    public SchedulesViewModel? Schedules { get; }

    /// <summary>Whether the scheduled runbooks' part shows.</summary>
    public bool HasSchedules => Schedules is not null;

    /// <summary>The time zone times are shown in, or null where there is no choice to make.</summary>
    public TimesViewModel? Times { get; }

    /// <summary>Whether there is a time zone to choose.</summary>
    public bool HasTimes => Times is not null;

    /// <summary>The APIs an HTTP request step can read, with their passwords and tokens; null where no profile is open, and the part is not shown.</summary>
    public ApisViewModel? Apis { get; init; }

    /// <summary>Whether the APIs part shows.</summary>
    public bool HasApis => Apis is not null;

    /// <summary>The settings file's profiles, and the form that adds one; null where no profile is open (the welcome page) or there is no file (the demo), and the part is not shown.</summary>
    public AddProfileViewModel? Profiles { get; init; }

    /// <summary>Whether the profiles part shows.</summary>
    public bool HasProfiles => Profiles is not null;

    /// <summary>The zoom.</summary>
    public ZoomViewModel Zoom { get; }

    /// <summary>The theme and the code's colours.</summary>
    public AppearanceViewModel Appearance { get; }

    /// <summary>The switch for Microsoft's KQL parser, its licence and what it is.</summary>
    public KqlParserViewModel Kql { get; }

    /// <summary>The keys that work on any page.</summary>
    public IReadOnlyList<Shortcut> Everywhere { get; } =
    [
        new("Ctrl+K", AppTexts.KeysPalette.Format()),
        new("Ctrl+P", AppTexts.KeysProfiles.Format()),
        new("Ctrl+=", AppTexts.KeysZoomIn.Format()),
        new("Ctrl+-", AppTexts.KeysZoomOut.Format()),
        new("Ctrl+0", AppTexts.KeysZoomReset.Format()),
        new("Esc", AppTexts.KeysEscape.Format()),
    ];

    /// <summary>The hunting page's keys.</summary>
    public IReadOnlyList<Shortcut> Hunting { get; } = [new("Ctrl+Enter", AppTexts.KeysHuntRun.Format()), new("Ctrl+O", AppTexts.KeysHuntPick.Format())];

    /// <summary>The PIM page's keys.</summary>
    public IReadOnlyList<Shortcut> PimKeys { get; } =
    [
        new("Ctrl+1 to 3", AppTexts.KeysPimTabs.Format()),
        new("Ctrl+F", AppTexts.KeysPimFilter.Format()),
        new("Esc", AppTexts.KeysPimClear.Format()),
        new("Space", AppTexts.KeysPimTick.Format()),
        new("Ctrl+A", AppTexts.KeysPimTickAll.Format()),
        new("Ctrl+Enter", AppTexts.KeysPimActOnTicked.Format()),
        new("Ctrl+C", AppTexts.KeysPimCopy.Format()),
    ];

    /// <summary>Every key the app answers to.</summary>
    public IEnumerable<Shortcut> Shortcuts => Everywhere.Concat(Hunting).Concat(PimKeys);

    /// <summary>The app's name and version.</summary>
    public string VersionText { get; }

    /// <summary>What it runs on.</summary>
    public string RuntimeText { get; }

    /// <summary>Where the settings file is.</summary>
    public string SettingsFileText { get; }

    /// <summary>Whether the last copy worked, or nothing.</summary>
    [ObservableProperty]
    public partial string CopiedText { get; private set; } = string.Empty;

    /// <summary>Opens the demo in a second window; null where the page is the demo's own, and the button is not shown.</summary>
    public Action? OpenDemo { get; init; }

    /// <summary>Whether the demo button shows.</summary>
    public bool HasDemo => OpenDemo is not null;

    [RelayCommand]
    private void OpenTheDemo() => OpenDemo?.Invoke();

    [RelayCommand]
    private void CopyAbout() =>
        CopiedText = (copy(string.Join(Environment.NewLine, VersionText, RuntimeText)) ? AppTexts.SettingsCopied : AppTexts.SettingsCopyFailed).Format();
}
