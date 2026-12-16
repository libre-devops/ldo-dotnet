using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Welcome;

/// <summary>
/// The welcome page's form for a first profile: it shows the file it would write as it is filled
/// in, checks it with the same reader the app opens with, writes it only where there is no file
/// (never over one), and then opens the app on it.
/// </summary>
public sealed partial class StarterFormViewModel : ObservableObject
{
    private readonly Func<string?> reload;

    /// <summary>Makes the form.</summary>
    /// <param name="path">Where the settings file goes.</param>
    /// <param name="reload">Reads the file again and opens the app on it: null once done, or why not.</param>
    public StarterFormViewModel(string path, Func<string?> reload)
    {
        SettingsFile = path;
        this.reload = reload;
    }

    /// <summary>The profile's name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    public partial string ProfileName { get; set; } = "main";

    /// <summary>The tenant's id.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    public partial string TenantId { get; set; } = string.Empty;

    /// <summary>Whether it signs in through a browser rather than the Azure CLI.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    [NotifyPropertyChangedFor(nameof(UseAzureCli))]
    public partial bool UseBrowser { get; set; }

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

    /// <summary>The Jira site, or empty for none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    public partial string JiraSite { get; set; } = string.Empty;

    /// <summary>The email the Jira token belongs to.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    public partial string JiraEmail { get; set; } = string.Empty;

    /// <summary>What was wrong with the last try, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string ProblemText { get; private set; } = string.Empty;

    /// <summary>What to do about it, or empty.</summary>
    [ObservableProperty]
    public partial string ProblemHint { get; private set; } = string.Empty;

    /// <summary>Whether the last try was refused.</summary>
    public bool HasProblem => ProblemText.Length > 0;

    /// <summary>The file it would write, as it stands.</summary>
    public string Preview => StarterSettings.Text(Answers);

    /// <summary>Where the file goes.</summary>
    public string SettingsFile { get; }

    private StarterAnswers Answers => new(ProfileName, TenantId, UseBrowser, ClientId, Description, JiraSite, JiraEmail);

    [RelayCommand]
    private void Write()
    {
        // Each step runs only when the one before it went well.
        string text = Preview;
        Show(Refusal(text) ?? Written(text) ?? Opened());
    }

    // The same reader the app opens with: a Jira site it cannot use would only be set aside
    // there, but here it is better said before anything is written.
    private Problem? Refusal(string text)
    {
        try
        {
            AppSettings settings = AppSettings.From(Core.Settings.SettingsFile.Parse(text, SettingsFile));
            return settings.AtlassianProblem;
        }
        catch (ConfigException error)
        {
            return Problem.From(error);
        }
    }

    // Written beside it and moved into place, never over a file that is there.
    private Problem? Written(string text)
    {
        string beside = SettingsFile + ".new";
        try
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(SettingsFile))!);
            File.WriteAllText(beside, text);
            File.Move(beside, SettingsFile, overwrite: false);
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            TryDelete(beside);
            return File.Exists(SettingsFile)
                ? Problem.From(new ConfigException(AppTexts.StarterThere.With(new TextValue("path", SettingsFile)), AppTexts.StarterThereHint.With()))
                : Problem.From(new ConfigException(AppTexts.StarterNotWritten.With(new TextValue("path", SettingsFile)), AppTexts.StarterNotWrittenHint.With()));
        }
    }

    private Problem? Opened() => reload() is { } reason
        ? Problem.From(new ConfigException(AppTexts.StarterNotOpened.With(new TextValue("reason", reason)), AppTexts.StarterNotOpenedHint.With()))
        : null;

    private void Show(Problem? problem)
    {
        ProblemText = problem?.Text ?? string.Empty;
        ProblemHint = problem?.Hint ?? string.Empty;
    }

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
