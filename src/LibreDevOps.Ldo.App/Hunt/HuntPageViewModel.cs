using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>
/// The hunting page: a KQL editor whose text is checked as it changes, and a button that runs the
/// query and shows the table it gives.
/// </summary>
public sealed partial class HuntPageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(HuntPageViewModel));

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => [new(AppTexts.PaletteHunt.Format(), Name, this, RunCommand)];

    /// <summary>A query to start the editor with in a real tenant: small, quick, and safe to run.</summary>
    public const string Starter = """
        // The ten devices seen most recently.
        DeviceInfo
        | where Timestamp > ago(1d)
        | summarize LastSeen = max(Timestamp) by DeviceName, OSPlatform
        | top 10 by LastSeen desc
        """;

    private readonly IHuntRunner runner;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private readonly IFileSaver? saver;

    /// <summary>Makes the page.</summary>
    /// <param name="runner">What runs a query.</param>
    /// <param name="query">The query the editor starts with.</param>
    /// <param name="clock">Tells the time, for a saved file's name.</param>
    /// <param name="copy">Puts text on the clipboard, and says whether it could.</param>
    /// <param name="saver">Saves a file where the person chooses; with none, results cannot be saved.</param>
    public HuntPageViewModel(IHuntRunner runner, string query, TimeProvider? clock = null, Func<string, bool>? copy = null, IFileSaver? saver = null)
        : base("hunt", AppTexts.HuntName.Format())
    {
        this.runner = runner;
        this.clock = clock ?? TimeProvider.System;
        this.copy = copy ?? (_ => false);
        this.saver = saver;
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
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial string ResultText { get; set; }

    /// <summary>Why the last run gave no table, or empty when it did.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorText { get; set; } = string.Empty;

    /// <summary>What to do about it, or empty.</summary>
    [ObservableProperty]
    public partial string ErrorHint { get; set; } = string.Empty;

    /// <summary>Whether a query is running now.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial bool IsRunning { get; set; }

    /// <summary>What the results card says: that a query is running, or what the last run gave.</summary>
    public string StatusText => IsRunning ? AppTexts.HuntRunning.Format() : ResultText;

    /// <summary>Whether the checks found anything.</summary>
    public bool HasProblems => Findings.Count > 0;

    /// <summary>Whether the last run failed.</summary>
    public bool HasError => ErrorText.Length > 0;

    /// <summary>Whether the last results have a row to copy or save.</summary>
    public bool HasRows => Result is { Rows.Count: > 0 };

    /// <summary>Whether results can be saved to a file here.</summary>
    public bool CanSave => saver is not null;

    partial void OnResultChanged(HuntResult? value)
    {
        OnPropertyChanged(nameof(HasRows));
        CopyResultsCommand.NotifyCanExecuteChanged();
        SaveResultsCommand.NotifyCanExecuteChanged();
    }

    // The clipboard gets tab-separated text, which pastes as a table into a spreadsheet, a Jira
    // comment or a chat.
    [RelayCommand(CanExecute = nameof(HasRows))]
    private void CopyResults()
    {
        HuntResult result = Result!;
        bool copied = copy(TableText.Tsv(result.Columns, result.Rows));
        Toast(new ToastEventArgs(copied ? AppTexts.HuntCopied.FormatCount(result.Rows.Count) : AppTexts.HuntCopyFailed.Format(), !copied));
    }

    private bool CanSaveRows() => HasRows && CanSave;

    // A file is CSV, named for when it is saved; a cancelled dialog says nothing.
    [RelayCommand(CanExecute = nameof(CanSaveRows))]
    private void SaveResults()
    {
        HuntResult result = Result!;
        string name = $"hunt-{clock.GetLocalNow():yyyyMMdd-HHmm}.csv";
        SaveOutcome outcome = saver!.Save(new FileOffer(name, "CSV", "csv", TableText.Csv(result.Columns, result.Rows)));
        if (outcome != SaveOutcome.Cancelled)
        {
            bool saved = outcome == SaveOutcome.Saved;
            Toast(new ToastEventArgs(saved ? AppTexts.HuntSaved.FormatCount(result.Rows.Count) : AppTexts.HuntSaveFailed.Format(), !saved));
        }
    }

    partial void OnQueryChanged(string value)
    {
        Findings = [.. KqlLinter.Check(value).Select(finding => new HuntFindingViewModel(finding))];
        ProblemsText = Findings.Count == 0 ? AppTexts.HuntProblemsNone.Format() : AppTexts.HuntProblemsCount.FormatCount(Findings.Count);
        int lines = value.Count(character => character == '\n') + 1;
        LineNumbers = string.Join('\n', Enumerable.Range(1, lines).Select(number => number.ToString(CultureInfo.InvariantCulture)));
    }

    // A query the checks reject is not sent: the service would only refuse it, more slowly.
    private bool CanRun() => !HasProblems;

    // A run that fails or is stopped leaves the last table as it was and says why; the rest of the
    // app carries on.
    [RelayCommand(CanExecute = nameof(CanRun), IncludeCancelCommand = true)]
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("hunt run");
        (ErrorText, ErrorHint, IsRunning) = (string.Empty, string.Empty, true);
        try
        {
            HuntResult result = await runner.RunAsync(Query, cancellationToken);
            Result = result;
            ResultText = result.Took > TimeSpan.Zero
                ? AppTexts.HuntResultsTimed.FormatCount(result.Rows.Count, new TextValue("seconds", Math.Round(result.Took.TotalSeconds, 1)))
                : AppTexts.HuntResultsCount.FormatCount(result.Rows.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            ErrorText = AppTexts.HuntStopped.Format();
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            (ErrorText, ErrorHint) = (problem.Text, problem.Hint ?? string.Empty);
        }
        finally
        {
            IsRunning = false;
        }
    }
}
