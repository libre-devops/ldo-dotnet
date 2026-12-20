using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// The page shown in place of the team's runbooks when the settings file's runbooks table cannot
/// be used. It says where the file is, what was wrong, and what a runbook looks like. The profiles'
/// own pages open either way. A settings file with no runbooks gets no such page: a person makes
/// their own on the My runbooks page.
/// </summary>
public sealed class RunbookHelpPageViewModel : PageViewModel
{
    /// <summary>A runbook, as the settings file writes it.</summary>
    public const string Example = /*lang=json,strict*/ """
        {
          "runbooks": {
            "windows-11-daily-checks": {
              "name": "Windows 11 daily checks",
              "steps": [
                { "id": "sign-in", "kind": "sign-in" },
                { "id": "pim", "kind": "pim", "after": ["sign-in"], "area": "entra",
                  "role": "Security Reader", "reason": "Daily checks", "duration": "1h" },
                { "id": "devices", "kind": "hunt", "after": ["pim"], "name": "Devices not seen today",
                  "query": ["DeviceInfo", "| summarize Last = max(Timestamp) by DeviceName",
                            "| where Last < ago(1d)"] },
                { "id": "jira", "kind": "jira", "after": ["devices"], "issue": "OPS-123" }
              ]
            }
          }
        }
        """;

    /// <summary>Makes the page.</summary>
    /// <param name="settingsFile">Where the settings file is.</param>
    /// <param name="problem">What was wrong with its runbooks, or null to show the page without one.</param>
    public RunbookHelpPageViewModel(string settingsFile, Problem? problem)
        : base("runs", AppTexts.RunsName.Format())
    {
        SettingsFile = settingsFile;
        ProblemText = problem?.Text ?? string.Empty;
        ProblemHint = problem?.Hint ?? string.Empty;
    }

    /// <inheritdoc />
    public override string Kind => "runs";

    /// <summary>Where the settings file is.</summary>
    public string SettingsFile { get; }

    /// <summary>What was wrong with the runbooks, or empty.</summary>
    public string ProblemText { get; }

    /// <summary>What to do about it, or empty.</summary>
    public string ProblemHint { get; }

    /// <summary>Whether something was wrong.</summary>
    public bool HasProblem => ProblemText.Length > 0;
}
