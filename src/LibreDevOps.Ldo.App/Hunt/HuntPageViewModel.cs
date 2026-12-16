using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>
/// The hunting page: a KQL editor whose text is checked as it changes, and a button that runs the
/// query and shows the table it gives.
/// </summary>
public sealed partial class HuntPageViewModel : PageViewModel
{
    private readonly IHuntRunner runner;

    /// <summary>Makes the page.</summary>
    /// <param name="runner">What runs a query.</param>
    /// <param name="query">The query the editor starts with.</param>
    public HuntPageViewModel(IHuntRunner runner, string query)
        : base("hunt", AppTexts.HuntName.Format())
    {
        this.runner = runner;
        Findings = [];
        LineNumbers = string.Empty;
        ProblemsText = string.Empty;
        ResultText = AppTexts.HuntResultsNone.Format();
        Query = query;
    }

    /// <summary>The query's text.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    public partial string Query { get; set; }

    /// <summary>What the checks found in the query as it stands.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblems))]
    public partial IReadOnlyList<HuntFindingViewModel> Findings { get; set; }

    /// <summary>The numbers down the editor's left edge, one to a line.</summary>
    [ObservableProperty]
    public partial string LineNumbers { get; set; }

    /// <summary>How many findings there are, in words, or that there are none.</summary>
    [ObservableProperty]
    public partial string ProblemsText { get; set; }

    /// <summary>The table the last run gave, or null before the first run.</summary>
    [ObservableProperty]
    public partial HuntResult? Result { get; set; }

    /// <summary>How many rows the last run gave, in words, or what to do to get some.</summary>
    [ObservableProperty]
    public partial string ResultText { get; set; }

    /// <summary>Whether the checks found anything.</summary>
    public bool HasProblems => Findings.Count > 0;

    partial void OnQueryChanged(string value)
    {
        Findings = [.. KqlLinter.Check(value).Select(finding => new HuntFindingViewModel(finding))];
        ProblemsText = Findings.Count == 0 ? AppTexts.HuntProblemsNone.Format() : AppTexts.HuntProblemsCount.FormatCount(Findings.Count);
        int lines = value.Count(character => character == '\n') + 1;
        LineNumbers = string.Join('\n', Enumerable.Range(1, lines).Select(number => number.ToString(CultureInfo.InvariantCulture)));
    }

    // A query the checks reject is not sent: the service would only refuse it, more slowly.
    private bool CanRun() => !HasProblems;

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        HuntResult result = await runner.RunAsync(Query, cancellationToken);
        Result = result;
        ResultText = result.Took > TimeSpan.Zero
            ? AppTexts.HuntResultsTimed.FormatCount(result.Rows.Count, new TextValue("seconds", Math.Round(result.Took.TotalSeconds, 1)))
            : AppTexts.HuntResultsCount.FormatCount(result.Rows.Count);
    }
}
