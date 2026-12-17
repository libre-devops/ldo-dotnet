using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>
/// Which checks a query gets as it is typed: the app's own, of strings, brackets and pipes, or
/// Microsoft's KQL parser (Kusto.Language, under the Apache License 2.0), which the person turns on in
/// Settings. One for the app: every page that checks a query asks it.
/// </summary>
public sealed partial class KqlChecks : ObservableObject
{
    private readonly Action<bool>? keep;

    /// <summary>Makes the choice.</summary>
    /// <param name="usesMicrosoft">Whether Microsoft's parser was turned on.</param>
    /// <param name="keep">Keeps the choice whenever it changes; with none, it lasts as long as the app.</param>
    public KqlChecks(bool usesMicrosoft = false, Action<bool>? keep = null)
    {
        UsesMicrosoft = usesMicrosoft;
        this.keep = keep;
    }

    /// <summary>Whether queries are checked with Microsoft's parser. Off until the person turns it on.</summary>
    [ObservableProperty]
    public partial bool UsesMicrosoft { get; set; }

    /// <summary>Checks a query.</summary>
    /// <param name="query">The query's text.</param>
    /// <param name="inWorkspace">Whether it runs in a Log Analytics workspace, whose tables the app does not know.</param>
    /// <returns>What was found, in the order it appears.</returns>
    public IReadOnlyList<KqlFinding> Check(string query, bool inWorkspace) =>
        !UsesMicrosoft ? KqlLinter.Check(query) : inWorkspace ? KustoCheck.Syntax(query) : KustoCheck.InDefender(query);

    partial void OnUsesMicrosoftChanged(bool value) => keep?.Invoke(value);
}
