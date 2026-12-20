using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The APIs part of Settings: each API the settings file names, for an HTTP request step, with
/// whether its password or token is set and the buttons that set and remove it. It reads nothing
/// from the store until <see cref="Refresh" />, which the app calls once it has started.
/// </summary>
public sealed class ApisViewModel
{
    /// <summary>Makes the part.</summary>
    /// <param name="apis">The APIs, or null when the settings file names none.</param>
    /// <param name="problem">What was wrong with the apis table, or null.</param>
    public ApisViewModel(HttpApis? apis, Problem? problem = null)
    {
        Rows = apis is null ? [] : [.. apis.All.Select(api => new ApiRowViewModel(api, apis))];
        ProblemText = problem is null ? string.Empty : AppTexts.SettingsApisProblem.Format(new TextValue("problem", problem.Text));
    }

    /// <summary>The APIs, in the settings file's order.</summary>
    public IReadOnlyList<ApiRowViewModel> Rows { get; }

    /// <summary>Whether there are APIs to list.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>Whether the settings file names none, and the part says how to add one.</summary>
    public bool HasNone => Rows.Count == 0 && !HasProblem;

    /// <summary>What was wrong with the apis table, or empty.</summary>
    public string ProblemText { get; }

    /// <summary>Whether the apis table couldn't be used.</summary>
    public bool HasProblem => ProblemText.Length > 0;

    /// <summary>Asks the store whether each API's password or token is set.</summary>
    public void Refresh()
    {
        foreach (ApiRowViewModel row in Rows)
        {
            row.Refresh();
        }
    }
}
