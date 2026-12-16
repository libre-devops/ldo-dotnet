using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Diagnostics;
using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>The frame round every page: the list of pages, the page on show, and who is signed in.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    /// <summary>Makes the frame, showing its first page.</summary>
    /// <param name="pages">The pages, in the order the list shows them. At least one.</param>
    /// <param name="signIn">The sign-in of the profile in use, or null when no profile is open.</param>
    /// <param name="isDemo">Whether the app is running over the made-up tenant.</param>
    /// <param name="version">The app's version.</param>
    /// <param name="profiles">The profile picker, or null when there is nothing to switch between.</param>
    /// <param name="reload">Reads the settings file again and opens the app on it: gives null once it has, or why it would not. Null when there is no file to read (the demo).</param>
    /// <param name="clock">Tells the time, for how long a note stays in the corner; the system's when null.</param>
    /// <param name="zoom">How large the window is drawn, shared by every frame; the actual size when null.</param>
    public ShellViewModel(IReadOnlyList<PageViewModel> pages, SignInViewModel? signIn, bool isDemo, string version, ProfilePickerViewModel? profiles = null, Func<string?>? reload = null, TimeProvider? clock = null, ZoomViewModel? zoom = null)
    {
        Pages = pages;
        Zoom = zoom ?? new ZoomViewModel();
        Toasts = new ToastsViewModel(clock ?? TimeProvider.System);
        foreach (PageViewModel page in pages)
        {
            page.Toasted += (_, note) => Toasts.Show(note);
        }

        SignIn = signIn;
        Profiles = profiles;
        this.reload = reload;
        IsDemo = isDemo;
        VersionText = AppTexts.ShellVersion.Format(new TextValue("version", version));
        StatusText = isDemo ? AppTexts.ShellDemo.Format() : string.Empty;
        CurrentPage = pages[0];
        Palette = new CommandPaletteViewModel(PaletteItems, Run);
    }

    private readonly Func<string?>? reload;

    /// <summary>The command palette.</summary>
    public CommandPaletteViewModel Palette { get; }

    /// <summary>The notes in the corner of the window.</summary>
    public ToastsViewModel Toasts { get; }

    /// <summary>How large the window is drawn.</summary>
    public ZoomViewModel Zoom { get; }

    /// <summary>Whether the settings file can be read again.</summary>
    public bool CanReload => reload is not null;

    /// <summary>Something the app has to say for a moment, such as why a reload was refused, or nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string NoticeText { get; set; } = string.Empty;

    /// <summary>Whether there is a notice.</summary>
    public bool HasNotice => NoticeText.Length > 0;

    /// <summary>Whether the settings file has changed on disk since this frame was made from it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OffersReload))]
    public partial bool SettingsChanged { get; set; }

    /// <summary>Whether the status bar offers to read the changed file.</summary>
    public bool OffersReload => SettingsChanged && CanReload;

    /// <summary>The pages, in the order the list shows them.</summary>
    public IReadOnlyList<PageViewModel> Pages { get; }

    /// <summary>The sign-in of the profile in use, or null when no profile is open.</summary>
    public SignInViewModel? SignIn { get; }

    /// <summary>Whether a profile is open, and so a sign-in to show.</summary>
    public bool HasSignIn => SignIn is not null;

    /// <summary>The profile picker, or null when there is nothing to switch between.</summary>
    public ProfilePickerViewModel? Profiles { get; }

    /// <summary>The Jira page, whose sign-in the header shows beside Microsoft's, or null when the app has none.</summary>
    public JiraPageViewModel? Jira => Pages.OfType<JiraPageViewModel>().FirstOrDefault();

    /// <summary>Whether the app has a Jira page.</summary>
    public bool HasJira => Jira is not null;

    /// <summary>Whether the app is running over the made-up tenant.</summary>
    public bool IsDemo { get; }

    /// <summary>The app's name and version, for the status bar.</summary>
    public string VersionText { get; }

    /// <summary>The status bar's standing note.</summary>
    public string StatusText { get; }

    /// <summary>The page on show.</summary>
    [ObservableProperty]
    public partial PageViewModel CurrentPage { get; set; }

    [RelayCommand]
    private void Show(PageViewModel page) => CurrentPage = page;

    // Each page knows whether it is on show, so it can tell what the person has seen.
    // The first page is set in the constructor, when there is no page before it.
    partial void OnCurrentPageChanged(PageViewModel oldValue, PageViewModel newValue)
    {
        oldValue?.IsShown = false;
        newValue.IsShown = true;
    }

    // Every page to go to, then each page's commands, then the Azure sign-in's.
    private List<PaletteItem> PaletteItems()
    {
        string pages = AppTexts.PalettePages.Format();
        List<PaletteItem> found = [.. Pages.Select(page => new PaletteItem(AppTexts.PaletteGo.Format(new TextValue("name", page.Name)), pages, page, null))];
        found.AddRange(Pages.OfType<IPaletteActions>().SelectMany(page => page.PaletteActions));
        if (SignIn is { } signIn)
        {
            string azure = AppTexts.PaletteAzure.Format();
            found.Add(new PaletteItem(AppTexts.PaletteSignIn.Format(), azure, null, signIn.SignInCommand));
            found.Add(new PaletteItem(AppTexts.PaletteSignOut.Format(), azure, null, signIn.SignOutCommand));
        }

        if (CanReload)
        {
            found.Add(new PaletteItem(AppTexts.SettingsReload.Format(), AppTexts.PaletteApp.Format(), null, ReloadCommand));
        }

        if (Profiles is { } profiles)
        {
            string group = AppTexts.PaletteProfiles.Format();
            found.AddRange(profiles.Choices.Where(choice => !choice.IsCurrent)
                .Select(choice => new PaletteItem(AppTexts.PaletteSwitch.Format(new TextValue("name", choice.Name)), group, null, new RelayCommand(() => profiles.ChooseCommand.Execute(choice)))));
        }

        return found;
    }

    private void Run(PaletteItem item)
    {
        if (item.Page is { } page)
        {
            CurrentPage = page;
        }

        if (item.Action?.CanExecute(null) == true)
        {
            item.Action.Execute(null);
        }
    }

    // Once read again, this frame is replaced: only a refusal is said here.
    [RelayCommand(CanExecute = nameof(CanReload))]
    private void Reload() =>
        NoticeText = reload?.Invoke() is { } refused ? AppTexts.SettingsReloadBusy.Format(new TextValue("reason", refused)) : string.Empty;

    // The header's profile button: looks at the sign-in again, as it always has, and opens the picker.
    [RelayCommand]
    private void OpenProfiles()
    {
        if (SignIn?.CheckCommand.CanExecute(null) == true)
        {
            SignIn.CheckCommand.Execute(null);
        }

        Profiles?.OpenCommand.Execute(null);
    }

    /// <summary>The diagnostics page, when the frame has one: the status bar counts its requests.</summary>
    public DiagnosticsPageViewModel? Diagnostics => Pages.OfType<DiagnosticsPageViewModel>().FirstOrDefault();

    /// <summary>Whether the frame has a diagnostics page.</summary>
    public bool HasDiagnostics => Diagnostics is not null;

    [RelayCommand]
    private void ShowDiagnostics()
    {
        if (Diagnostics is { } diagnostics)
        {
            CurrentPage = diagnostics;
        }
    }

    [RelayCommand]
    private void ShowJira()
    {
        if (Jira is { } jira)
        {
            CurrentPage = jira;
        }
    }
}
