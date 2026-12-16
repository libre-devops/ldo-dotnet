using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>The frame round every page: the list of pages, the page on show, and who is signed in.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    /// <summary>Makes the frame, showing its first page.</summary>
    /// <param name="pages">The pages, in the order the list shows them. At least one.</param>
    /// <param name="profileName">The name of the profile in use.</param>
    /// <param name="isDemo">Whether the app is running over the made-up tenant.</param>
    /// <param name="version">The app's version.</param>
    public ShellViewModel(IReadOnlyList<PageViewModel> pages, string profileName, bool isDemo, string version)
    {
        Pages = pages;
        ProfileName = profileName;
        IsDemo = isDemo;
        VersionText = AppTexts.ShellVersion.Format(new TextValue("version", version));
        StatusText = isDemo ? AppTexts.ShellDemo.Format() : string.Empty;
        CurrentPage = pages[0];
    }

    /// <summary>The pages, in the order the list shows them.</summary>
    public IReadOnlyList<PageViewModel> Pages { get; }

    /// <summary>The name of the profile in use.</summary>
    public string ProfileName { get; }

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
}
