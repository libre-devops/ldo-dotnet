using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>One of the settings file's profiles, as the Settings page lists it.</summary>
/// <param name="Name">The profile's name.</param>
/// <param name="SignIn">How it signs in.</param>
/// <param name="Description">What it is, or empty.</param>
/// <param name="IsCurrent">Whether it is the one open.</param>
public sealed record ProfileRow(string Name, string SignIn, string Description, bool IsCurrent)
{
    /// <summary>Whether it has a description to show.</summary>
    public bool HasDescription => Description.Length > 0;
}

/// <summary>
/// The Settings page's profiles: the ones in the settings file, and a form that adds another,
/// such as a browser sign-in beside an Azure CLI one. The form adds the profile after the last
/// one and changes nothing else in the file, checks the result with the same reader the app
/// opens with, and then reloads the settings, which keeps the profile and page that are open.
/// </summary>
public sealed partial class AddProfileViewModel : ObservableObject
{
    private readonly string tenant;
    private readonly Func<string?> reload;

    /// <summary>Makes the profiles part.</summary>
    /// <param name="path">The settings file.</param>
    /// <param name="profiles">The profiles in it.</param>
    /// <param name="current">The profile open: its tenant is offered for the new one.</param>
    /// <param name="reload">Reads the file again and opens the app on it: null once done, or why not.</param>
    public AddProfileViewModel(string path, IReadOnlyList<TenantProfile> profiles, TenantProfile current, Func<string?> reload)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(current);
        SettingsFile = path;
        tenant = current.TenantId;
        this.reload = reload;
        Profiles = [.. profiles.Select(each => new ProfileRow(each.Name, SignIn(each.Auth), each.Description ?? string.Empty, each.Name == current.Name))];
        Taken = [.. profiles.Select(each => each.Name)];
    }

    /// <summary>The settings file the profile goes into.</summary>
    public string SettingsFile { get; }

    /// <summary>The profiles in the file.</summary>
    public IReadOnlyList<ProfileRow> Profiles { get; }

    /// <summary>Whether the form is open.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsClosed))]
    public partial bool IsOpen { get; private set; }

    /// <summary>Whether the form is closed, and the button that opens it shows.</summary>
    public bool IsClosed => !IsOpen;

    /// <summary>The new profile's name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    public partial string ProfileName { get; set; } = string.Empty;

    /// <summary>The tenant's id.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    public partial string TenantId { get; set; } = string.Empty;

    /// <summary>Whether it signs in through a browser rather than the Azure CLI.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    [NotifyPropertyChangedFor(nameof(UseAzureCli))]
    public partial bool UseBrowser { get; set; } = true;

    /// <summary>Whether it signs in through the Azure CLI: the other side of <see cref="UseBrowser" />, for the choice's second button.</summary>
    public bool UseAzureCli
    {
        get => !UseBrowser;
        set => UseBrowser = !value;
    }

    /// <summary>The app registration's client id, for a browser sign-in.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    public partial string ClientId { get; set; } = string.Empty;

    /// <summary>What the profile is.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    public partial string Description { get; set; } = string.Empty;

    /// <summary>What went wrong with the last try, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string ProblemText { get; private set; } = string.Empty;

    /// <summary>What to do about it.</summary>
    [ObservableProperty]
    public partial string ProblemHint { get; private set; } = string.Empty;

    /// <summary>Whether there is a problem to show.</summary>
    public bool HasProblem => ProblemText.Length > 0;

    /// <summary>The profile as it goes into the file.</summary>
    public string Preview => ProfileAdding.Text(Answers);

    private IReadOnlyList<string> Taken { get; }

    private NewProfile Answers => new(ProfileName, TenantId, UseBrowser, ClientId, Description);

    // A name not used yet: browser, then browser-2 and on.
    private string FreeName()
    {
        string name = "browser";
        for (int i = 2; Taken.Contains(name); i++)
        {
            name = $"browser-{i}";
        }

        return name;
    }

    [RelayCommand]
    private void Open()
    {
        (ProfileName, TenantId, UseBrowser, ClientId, Description) = (FreeName(), tenant, true, string.Empty, string.Empty);
        Show(null);
        IsOpen = true;
    }

    [RelayCommand]
    private void Cancel()
    {
        Show(null);
        IsOpen = false;
    }

    // Each step runs only when the one before it went well.
    [RelayCommand]
    private void Add() => Show(Added() ?? Reloaded());

    private Problem? Added()
    {
        string beside = SettingsFile + ".new";
        try
        {
            string text = ProfileAdding.Into(File.ReadAllText(SettingsFile), Answers, SettingsFile);
            File.WriteAllText(beside, text);
            File.Move(beside, SettingsFile, overwrite: true);
            return null;
        }
        catch (ConfigException error)
        {
            return Problem.From(error);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            TryDelete(beside);
            return Problem.From(new ConfigException(AppTexts.AddProfileNotWritten.With(new TextValue("path", SettingsFile), new TextValue("reason", error.Message)), AppTexts.AddProfileNotWrittenHint.With()));
        }
    }

    private Problem? Reloaded() => reload() is { } reason
        ? Problem.From(new ConfigException(AppTexts.AddProfileNotReloaded.With(new TextValue("reason", reason)), AppTexts.AddProfileNotReloadedHint.With()))
        : null;

    private void Show(Problem? problem)
    {
        ProblemText = problem?.Text ?? string.Empty;
        ProblemHint = problem?.Hint ?? string.Empty;
    }

    private static string SignIn(SignInMethod method) =>
        method == SignInMethod.Interactive ? AppTexts.AddProfileBrowser.Format() : AppTexts.AddProfileAzureCli.Format();

    private static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Left behind, it is only a copy beside the file: the next try writes over it.
        }
    }
}
