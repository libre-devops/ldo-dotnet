using System.Collections.ObjectModel;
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
    /// <param name="rail">The rail's layout, shared by every frame; one for this frame alone when null.</param>
    public ShellViewModel(IReadOnlyList<PageViewModel> pages, SignInViewModel? signIn, bool isDemo, string version, ProfilePickerViewModel? profiles = null, Func<string?>? reload = null, TimeProvider? clock = null, ZoomViewModel? zoom = null, RailLayoutKeeper? rail = null)
    {
        ArgumentNullException.ThrowIfNull(pages);
        shown = [.. pages];
        Pages = new ReadOnlyObservableCollection<PageViewModel>(shown);
        Zoom = zoom ?? new ZoomViewModel();
        Toasts = new ToastsViewModel(clock ?? TimeProvider.System, Open);
        foreach (PageViewModel page in pages)
        {
            page.Toasted += OnToasted;
        }

        SignIn = signIn;
        Profiles = profiles;
        this.reload = reload;
        IsDemo = isDemo;
        VersionText = AppTexts.ShellVersion.Format(new TextValue("version", version));
        StatusText = isDemo ? AppTexts.ShellDemo.Format() : string.Empty;
        CurrentPage = pages[0];
        Rail = new RailViewModel(new ReadOnlyObservableCollection<PageViewModel>(shown), () => CurrentPage, page => CurrentPage = page, rail ?? new RailLayoutKeeper(RailLayout.Empty), Toasts.Show);
        Palette = new CommandPaletteViewModel(PaletteItems, Run);
    }

    private readonly Func<string?>? reload;

    // The rail's pages: a runbook the person saves or deletes is put on or taken off while the app runs.
    private readonly ObservableCollection<PageViewModel> shown;

    /// <summary>The command palette.</summary>
    public CommandPaletteViewModel Palette { get; }

    /// <summary>The rail of pages down the side.</summary>
    public RailViewModel Rail { get; }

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

    /// <summary>Puts a page on the rail: in place of the one with its id, or else at a place.</summary>
    /// <param name="page">The page.</param>
    /// <param name="place">Where it goes when no page has its id.</param>
    public void Put(PageViewModel page, int place)
    {
        ArgumentNullException.ThrowIfNull(page);
        page.Toasted += OnToasted;
        int at = IndexOf(page.Id);
        if (at < 0)
        {
            shown.Insert(Math.Clamp(place, 0, shown.Count), page);
            return;
        }

        PageViewModel old = shown[at];
        old.Toasted -= OnToasted;
        shown[at] = page;
        if (CurrentPage == old)
        {
            CurrentPage = page;
        }
    }

    /// <summary>Takes a page off the rail; if it was on show, the first page is shown.</summary>
    /// <param name="id">The page's id.</param>
    public void Take(string id)
    {
        int at = IndexOf(id);
        if (at < 0)
        {
            return;
        }

        PageViewModel old = shown[at];
        old.Toasted -= OnToasted;
        shown.RemoveAt(at);
        if (CurrentPage == old)
        {
            CurrentPage = shown[0];
        }
    }

    /// <summary>
    /// Asked as the window closes, or Windows ends the session: whether it may close now. A page
    /// holding work not saved is shown, asking Save, Don't save or Cancel, and the window stays
    /// open; once the person has answered, the page calls <paramref name="close" /> itself.
    /// </summary>
    /// <param name="close">Closes the window.</param>
    /// <returns>Whether nothing would be lost, so it may close at once.</returns>
    public bool MayClose(Action close)
    {
        ArgumentNullException.ThrowIfNull(close);
        foreach (PageViewModel page in shown)
        {
            if (page is IAsksBeforeClosing asks && asks.AsksBeforeClosing(close))
            {
                CurrentPage = page;
                return false;
            }
        }

        return true;
    }

    private int IndexOf(string id)
    {
        for (int at = 0; at < shown.Count; at++)
        {
            if (shown[at].Id == id)
            {
                return at;
            }
        }

        return -1;
    }

    private void OnToasted(object? sender, ToastEventArgs note) => Toasts.Show(note);

    [RelayCommand]
    private void Show(PageViewModel page) => CurrentPage = page;

    // A note's Open button: the page by its id, as it is now (one saved again is a new page), and
    // nothing when it has left the rail since.
    private void Open(string id)
    {
        int at = IndexOf(id);
        if (at >= 0)
        {
            CurrentPage = shown[at];
        }
    }

    // Each page knows whether it is on show, so it can tell what the person has seen.
    // The first page is set in the constructor, when there is no page before it.
    partial void OnCurrentPageChanged(PageViewModel oldValue, PageViewModel newValue)
    {
        oldValue?.IsShown = false;
        newValue.IsShown = true;

        // Null while the constructor sets the first page, before the rail is made.
        Rail?.OnCurrentChanged();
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
