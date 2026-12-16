using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Jira;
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
    public ShellViewModel(IReadOnlyList<PageViewModel> pages, SignInViewModel? signIn, bool isDemo, string version)
    {
        Pages = pages;
        SignIn = signIn;
        IsDemo = isDemo;
        VersionText = AppTexts.ShellVersion.Format(new TextValue("version", version));
        StatusText = isDemo ? AppTexts.ShellDemo.Format() : string.Empty;
        CurrentPage = pages[0];
        Palette = new CommandPaletteViewModel(PaletteItems, Run);
    }

    /// <summary>The command palette.</summary>
    public CommandPaletteViewModel Palette { get; }

    /// <summary>The pages, in the order the list shows them.</summary>
    public IReadOnlyList<PageViewModel> Pages { get; }

    /// <summary>The sign-in of the profile in use, or null when no profile is open.</summary>
    public SignInViewModel? SignIn { get; }

    /// <summary>Whether a profile is open, and so a sign-in to show.</summary>
    public bool HasSignIn => SignIn is not null;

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

    [RelayCommand]
    private void ShowJira()
    {
        if (Jira is { } jira)
        {
            CurrentPage = jira;
        }
    }
}
