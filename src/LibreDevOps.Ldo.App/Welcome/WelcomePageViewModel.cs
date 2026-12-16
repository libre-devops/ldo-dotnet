using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.App.Welcome;

/// <summary>
/// The page the app opens on when it has no profile to open: where the settings file is, what a
/// profile in it looks like, what was wrong with it when it could not be used, and the demo.
/// </summary>
public sealed partial class WelcomePageViewModel : PageViewModel
{
    /// <summary>A profile as the settings file holds it: laid out as the CLI's config, with its keys.</summary>
    public const string Example = /*lang=json,strict*/ """
        {
          "microsoft": {
            "default_profile": "contoso",
            "profiles": {
              "contoso": {
                "tenant_id": "00000000-0000-0000-0000-000000000000",
                "auth": "azure-cli",
                "description": "Contoso production"
              }
            }
          }
        }
        """;

    private readonly Action openDemo;

    /// <summary>Makes the page.</summary>
    /// <param name="settingsFile">Where the settings file is, or would be.</param>
    /// <param name="problem">What was wrong with the file, or null when there was no profile in it.</param>
    /// <param name="openDemo">Opens a copy of the app over the made-up tenant.</param>
    /// <param name="starter">The form that writes a first file, offered only when there is none; null for none.</param>
    public WelcomePageViewModel(string settingsFile, Problem? problem, Action openDemo, StarterFormViewModel? starter = null)
        : base("welcome", AppTexts.WelcomeName.Format())
    {
        SettingsFile = settingsFile;
        Starter = starter;
        ProblemText = problem?.Text ?? string.Empty;
        ProblemHint = problem?.Hint ?? string.Empty;
        this.openDemo = openDemo;
    }

    /// <summary>Where the settings file is, or would be.</summary>
    public string SettingsFile { get; }

    /// <summary>What was wrong with the file, or empty.</summary>
    public string ProblemText { get; }

    /// <summary>What to do about it, or empty.</summary>
    public string ProblemHint { get; }

    /// <summary>The form that writes a first file, or null when there is a file already.</summary>
    public StarterFormViewModel? Starter { get; }

    /// <summary>Whether the form is offered.</summary>
    public bool HasStarter => Starter is not null;

    /// <summary>Whether the example of a file is shown instead: there is one the form will not write over.</summary>
    public bool ShowsExample => Starter is null;

    /// <summary>Whether the file could not be used.</summary>
    public bool HasProblem => ProblemText.Length > 0;

    [RelayCommand]
    private void OpenDemo() => openDemo();
}
