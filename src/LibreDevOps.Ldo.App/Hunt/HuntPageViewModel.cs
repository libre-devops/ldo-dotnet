using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>
/// The hunting page: a KQL editor whose text is checked as it changes, and a button that runs the
/// query and shows the table it gives.
/// </summary>
public sealed partial class HuntPageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(HuntPageViewModel));

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteHunt.Format(), Name, this, RunCommand),
        new(AppTexts.PaletteHuntPick.Format(), Name, this, OpenPickerCommand),
        .. library.Entries.Select(entry => new PaletteItem(AppTexts.PaletteHuntOpen.Format(new TextValue("name", entry.Name)), FromText(entry), this, new RelayCommand(() => OpenQuery(entry.Query, entry.Window)))),
    ];

    // The most queries kept from earlier in the session: enough for a morning, small enough to scan.
    private const int MostEarlier = 30;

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
    private readonly HuntLibrary library;
    private readonly AtlassianSession? jira;
    private readonly Func<WorkspaceRef, IHuntRunner>? inWorkspace;
    private readonly List<HuntChoice> earlier = [];
    private readonly Action<string, HuntWindow, string?, HuntEntry?>? useInRunbook;

    // One runner for each workspace named, so a name or resource id is looked up only once.
    private readonly Dictionary<WorkspaceRef, IHuntRunner> workspaceRunners = [];

    // The query and window the results on show came from, for a record of them: the editor may
    // have been changed since.
    private (string Query, HuntWindow Window) ran = (string.Empty, HuntWindow.LastMonth);

    // The issue the last record went to, to start the next one with.
    private string lastIssue = string.Empty;

    private readonly KqlChecks checks;

    /// <summary>Makes the page.</summary>
    /// <param name="runner">What runs a query.</param>
    /// <param name="query">The query the editor starts with.</param>
    /// <param name="clock">Tells the time, for a saved file's name.</param>
    /// <param name="copy">Puts text on the clipboard, and says whether it could.</param>
    /// <param name="saver">Saves a file where the person chooses; with none, results cannot be saved.</param>
    /// <param name="library">The team's hunts to open; none when not given.</param>
    /// <param name="jira">The Atlassian site's session, to record results in Jira; with none, they cannot be.</param>
    /// <param name="inWorkspace">Makes what runs a query in a Log Analytics workspace; with none, queries run in Defender XDR only.</param>
    /// <param name="workspace">The profile's own workspace, to start the workspace box with.</param>
    /// <param name="checks">Which checks a query gets; the app's own when not given.</param>
    /// <param name="useInRunbook">
    /// Puts a query, its window and its workspace (null for Defender XDR) in the runbook builder as a
    /// hunt step, with the library's hunt it is when it is one unchanged (null otherwise); none where
    /// there is no builder.
    /// </param>
    public HuntPageViewModel(IHuntRunner runner, string query, TimeProvider? clock = null, Func<string, bool>? copy = null, IFileSaver? saver = null, HuntLibrary? library = null, AtlassianSession? jira = null, Func<WorkspaceRef, IHuntRunner>? inWorkspace = null, WorkspaceRef? workspace = null, KqlChecks? checks = null, Action<string, HuntWindow, string?, HuntEntry?>? useInRunbook = null)
        : base("hunt", AppTexts.HuntName.Format())
    {
        this.checks = checks ?? new KqlChecks();
        this.checks.PropertyChanged += (_, _) => CheckQuery();
        this.useInRunbook = useInRunbook;
        this.runner = runner;
        this.clock = clock ?? TimeProvider.System;
        this.copy = copy ?? (_ => false);
        this.saver = saver;
        this.library = library ?? HuntLibrary.Empty;
        this.jira = jira;
        this.inWorkspace = inWorkspace;
        Workspace = workspace?.Value ?? string.Empty;
        Findings = [];
        LineNumbers = string.Empty;
        ProblemsText = string.Empty;
        ResultText = AppTexts.HuntResultsNone.Format();
        Query = query;
    }

    /// <summary>Whether a query can be run in a Log Analytics workspace here.</summary>
    public bool CanUseWorkspaces => inWorkspace is not null;

    /// <summary>Whether the query runs in a Log Analytics workspace rather than Defender XDR.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InDefender))]
    public partial bool InWorkspace { get; set; }

    /// <summary>Whether the query runs in Defender XDR: the other side of <see cref="InWorkspace"/>, for the choice's other chip.</summary>
    public bool InDefender => !InWorkspace;

    /// <summary>The workspace a query runs in, by any of its three names.</summary>
    [ObservableProperty]
    public partial string Workspace { get; set; }

    /// <summary>The query's text.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    public partial string Query { get; set; }

    /// <summary>What the checks found in the query as it stands.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblems))]
    [NotifyPropertyChangedFor(nameof(HasErrors))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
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

    /// <summary>The windows a hunt can look back over, longest first, one chosen.</summary>
    public IReadOnlyList<HuntWindowChoice> Windows { get; } = [.. HuntWindows.All.Select(window => new HuntWindowChoice(window) { IsChosen = window == HuntWindow.LastMonth })];

    /// <summary>How far back the next run looks: the last 30 days until another is chosen.</summary>
    public HuntWindow Window => Windows.First(choice => choice.IsChosen).Window;

    /// <summary>Whether a query is running now.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(ShowOnlyCommand), nameof(LeaveOutValueCommand))]
    public partial bool IsRunning { get; set; }

    /// <summary>What the results card says: that a query is running, or what the last run gave.</summary>
    public string StatusText => IsRunning ? AppTexts.HuntRunning.Format() : ResultText;

    /// <summary>Whether the checks found anything.</summary>
    public bool HasProblems => Findings.Count > 0;

    /// <summary>Whether any of them is an error, which stops the query being run; a warning does not.</summary>
    public bool HasErrors => Findings.Any(finding => finding.IsError);

    /// <summary>Whether the last run failed.</summary>
    public bool HasError => ErrorText.Length > 0;

    /// <summary>Whether the last results have a row to copy or save.</summary>
    public bool HasRows => Result is { Rows.Count: > 0 };

    /// <summary>The last results as they are looked at: sorted, and narrowed by the find box; null before a run.</summary>
    [ObservableProperty]
    public partial ResultGridViewModel? Table { get; private set; }

    /// <summary>Whether results can be saved to a file here.</summary>
    public bool CanSave => saver is not null;

    /// <summary>The queries from earlier in the session, newest first: each one run, and each one put aside by opening another.</summary>
    public IReadOnlyList<HuntChoice> Earlier => earlier;

    /// <summary>The picker open over the page, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPicker))]
    public partial HuntPickerViewModel? Picker { get; private set; }

    /// <summary>Whether the picker is open.</summary>
    public bool HasPicker => Picker is not null;

    // The team's hunts first, then the runbooks', then what was run or put aside earlier.
    [RelayCommand]
    private void OpenPicker()
    {
        List<HuntChoice> choices = [.. library.Entries.Select(entry => new HuntChoice(entry.Name, FromText(entry), entry.Purpose ?? string.Empty, entry.Query, IsEarlier: false, entry.Window)), .. earlier];
        Picker = new HuntPickerViewModel(choices, library.Problem is { } problem ? AppTexts.HuntPickProblem.Format(new TextValue("problem", string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()))) : string.Empty, choice => OpenQuery(choice.Query, choice.Window));
    }

    [RelayCommand]
    private void ClosePicker() => Picker = null;

    /// <summary>Whether a query can be put in the runbook builder from here.</summary>
    public bool CanUseInRunbook => useInRunbook is not null;

    // The query worked on here, as a runbook's hunt step: with its window, and its workspace when
    // it runs in one, so the runbook runs what was tried.
    private bool CanUseQueryInRunbook() => useInRunbook is not null && !string.IsNullOrWhiteSpace(Query);

    // A hunt from the library, unchanged, goes with its name and description, and as its runbook's
    // step holds it: without the empty values this page declares for what that runbook gives it,
    // which would hide what the runbook it goes into gives.
    [RelayCommand(CanExecute = nameof(CanUseQueryInRunbook))]
    private void UseInRunbook()
    {
        HuntEntry? entry = library.Entries.FirstOrDefault(kept => string.Equals(kept.Query.Trim(), Query.Trim(), StringComparison.Ordinal));
        useInRunbook?.Invoke(entry?.ForStep.Trim() ?? Query.Trim(), Window, InWorkspace && Workspace.Trim().Length > 0 ? Workspace.Trim() : null, entry);
    }

    /// <summary>
    /// Opens a query as a runbook's hunt step runs it: its query, how far back it looks, and where,
    /// to look at its rows here and take the hunt further. A query in the editor not yet kept is put
    /// with the earlier ones, as when a hunt is opened.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="window">How far back it looks.</param>
    /// <param name="workspace">The workspace it runs in, or null for Defender XDR.</param>
    public void Open(string query, HuntWindow window, string? workspace)
    {
        OpenQuery(query, window);
        bool there = workspace is not null && CanUseWorkspaces;
        if (there)
        {
            Workspace = workspace!;
        }

        ChooseWhere(there ? "workspace" : "defender");
    }

    // The query in the editor is never lost: one that was changed and not yet kept is put with the
    // earlier ones before another takes its place. The last table belonged to it, so it goes too.
    // A hunt opened brings its window with it.
    private void OpenQuery(string query, HuntWindow window)
    {
        Picker = null;
        if (query == Query)
        {
            ChooseWindow(Windows.First(choice => choice.Window == window));
            return;
        }

        // Put aside with the window it had, before the one opened brings its own.
        if (!string.IsNullOrWhiteSpace(Query) && !Kept(Query))
        {
            Remember(Query, AppTexts.HuntEarlierPutAside.Format(), Window);
        }

        ChooseWindow(Windows.First(choice => choice.Window == window));
        Query = query;
        Result = null;
        (ErrorText, ErrorHint) = (string.Empty, string.Empty);
        ResultText = AppTexts.HuntResultsNone.Format();
    }

    private bool Kept(string query) => library.Entries.Any(entry => entry.Query == query) || earlier.Any(choice => choice.Query == query);

    private void Remember(string query, string outcome, HuntWindow window)
    {
        _ = earlier.RemoveAll(choice => choice.Query == query);
        string first = query.Split('\n').Select(line => line.Trim()).FirstOrDefault(line => line.Length > 0 && !line.StartsWith("//", StringComparison.Ordinal)) ?? query.Trim();
        string when = clock.GetLocalNow().ToString("HH:mm", CultureInfo.InvariantCulture);
        earlier.Insert(0, new HuntChoice(first, AppTexts.HuntEarlierFrom.Format(new TextValue("time", when), new TextValue("outcome", outcome)), string.Empty, query, IsEarlier: true, window));
        if (earlier.Count > MostEarlier)
        {
            earlier.RemoveAt(earlier.Count - 1);
        }

        OnPropertyChanged(nameof(Earlier));
    }

    private static string FromText(HuntEntry entry) =>
        entry.Runbook is { } runbook ? AppTexts.HuntFromRunbook.Format(new TextValue("runbook", runbook)) : AppTexts.HuntFromTeam.Format();

    partial void OnResultChanged(HuntResult? value)
    {
        Table = value is null ? null : new ResultGridViewModel(value.Columns, value.Rows, clock.LocalTimeZone);
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(CanRecord));
        CopyResultsCommand.NotifyCanExecuteChanged();
        SaveResultsCommand.NotifyCanExecuteChanged();
        OpenRecordCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Whether the results can be recorded in Jira: there is a site, and a table to record.</summary>
    public bool CanRecord => jira is not null && Result is not null;

    /// <summary>The record open over the page, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRecord))]
    [NotifyCanExecuteChangedFor(nameof(OpenRecordCommand))]
    public partial HuntRecordViewModel? Record { get; private set; }

    /// <summary>Whether a record is open.</summary>
    public bool HasRecord => Record is not null;

    private bool CanOpenRecord() => CanRecord && Record is null;

    // The rows as shown go in, with the query and window they came from. One record at a time:
    // a second is not opened over the first.
    [RelayCommand(CanExecute = nameof(CanOpenRecord))]
    private void OpenRecord()
    {
        if (Record is null && jira is not null && Table is { } table)
        {
            Record = new HuntRecordViewModel(jira, HuntRecord.Text(clock.GetLocalNow(), ran.Query, ran.Window, table), lastIssue, clock);
        }
    }

    // A record being read or sent is let finish: it is closed once it has.
    [RelayCommand]
    private void CloseRecord()
    {
        if (Record is { IsBusy: false } record)
        {
            lastIssue = record.Issue;
            Record = null;
        }
    }

    // The clipboard gets tab-separated text, which pastes as a table into a spreadsheet, a Jira
    // comment or a chat.
    [RelayCommand]
    private void ChooseWindow(HuntWindowChoice? choice)
    {
        if (choice is null)
        {
            return;
        }

        foreach (HuntWindowChoice each in Windows)
        {
            each.IsChosen = each == choice;
        }

        OnPropertyChanged(nameof(Window));
    }

    [RelayCommand(CanExecute = nameof(HasRows))]
    private void CopyResults()
    {
        ResultGridViewModel table = Table!;
        bool copied = copy(TableText.Tsv(table.ColumnNames, table.ShownRows));
        Toast(new ToastEventArgs(copied ? AppTexts.HuntCopied.FormatCount(table.ShownRows.Count) : AppTexts.HuntCopyFailed.Format(), !copied));
    }

    // A cell's value becomes a where line at the end of the query, which then runs: the line
    // filters what the query gives, so it is right whatever the query does before it.
    private bool CanFilter(ResultCell? cell) => !IsRunning && cell is not null && FilterLine(cell, keep: true) is not null;

    [RelayCommand(CanExecute = nameof(CanFilter))]
    private Task ShowOnlyAsync(ResultCell? cell) => FilterAsync(cell, keep: true);

    [RelayCommand(CanExecute = nameof(CanFilter))]
    private Task LeaveOutValueAsync(ResultCell? cell) => FilterAsync(cell, keep: false);

    private async Task FilterAsync(ResultCell? cell, bool keep)
    {
        if (cell is null || FilterLine(cell, keep) is not { } line)
        {
            return;
        }

        Query = Query.TrimEnd() + Environment.NewLine + line;
        if (RunCommand.CanExecute(null))
        {
            await RunCommand.ExecuteAsync(null);
        }
    }

    // The line that keeps, or leaves out, the rows holding a cell's value, written for the cell's
    // column and type from the result the table was made from; null when it cannot be written safely.
    private string? FilterLine(ResultCell cell, bool keep) =>
        Result is { } result && cell.Column < result.Columns.Count
            ? KqlFilter.Where(result.Columns[cell.Column], result.TypeOf(cell.Column), cell.Text, keep)
            : null;

    [RelayCommand]
    private void CopyValue(ResultCell? cell)
    {
        if (cell is not null)
        {
            bool copied = copy(cell.Text);
            Toast(new ToastEventArgs(copied ? AppTexts.HuntValueCopied.Format() : AppTexts.HuntCopyFailed.Format(), !copied));
        }
    }

    private bool CanSaveRows() => HasRows && CanSave;

    // A file is CSV, named for when it is saved; a cancelled dialog says nothing.
    [RelayCommand(CanExecute = nameof(CanSaveRows))]
    private void SaveResults()
    {
        ResultGridViewModel table = Table!;
        string name = $"hunt-{clock.GetLocalNow():yyyyMMdd-HHmm}.csv";
        SaveOutcome outcome = saver!.Save(new FileOffer(name, "CSV", "csv", TableText.Csv(table.ColumnNames, table.ShownRows)));
        if (outcome != SaveOutcome.Cancelled)
        {
            bool saved = outcome == SaveOutcome.Saved;
            Toast(new ToastEventArgs(saved ? AppTexts.HuntSaved.FormatCount(table.ShownRows.Count) : AppTexts.HuntSaveFailed.Format(), !saved));
        }
    }

    partial void OnQueryChanged(string value)
    {
        CheckQuery();
        UseInRunbookCommand.NotifyCanExecuteChanged();
        int lines = value.Count(character => character == '\n') + 1;
        LineNumbers = string.Join('\n', Enumerable.Range(1, lines).Select(number => number.ToString(CultureInfo.InvariantCulture)));
    }

    // A workspace's tables are not Defender's, so moving between them checks the query again.
    partial void OnInWorkspaceChanged(bool value) => CheckQuery();

    private void CheckQuery()
    {
        Findings = [.. checks.Check(Query, InWorkspace).Select(finding => new HuntFindingViewModel(finding))];
        ProblemsText = Findings.Count == 0 ? AppTexts.HuntProblemsNone.Format() : AppTexts.HuntProblemsCount.FormatCount(Findings.Count);
    }

    // A chip clicked toggles itself before this runs, so both are told again even when the choice
    // stays as it was: a chip chosen twice stays chosen.
    [RelayCommand]
    private void ChooseWhere(string? where)
    {
        InWorkspace = where == "workspace";
        OnPropertyChanged(nameof(InWorkspace));
        OnPropertyChanged(nameof(InDefender));
    }

    // Defender XDR's runner, or the chosen workspace's, made once for each workspace.
    private IHuntRunner Runner()
    {
        if (!InWorkspace || inWorkspace is null)
        {
            return runner;
        }

        WorkspaceRef workspace = WorkspaceRef.Parse(Workspace);
        if (!workspaceRunners.TryGetValue(workspace, out IHuntRunner? found))
        {
            workspaceRunners[workspace] = found = inWorkspace(workspace);
        }

        return found;
    }

    // A query the checks reject is not sent: the service would only refuse it, more slowly.
    // A warning rests on the app's copy of Defender's tables, which Defender has the last word on.
    private bool CanRun() => !HasErrors;

    // A run that fails or is stopped leaves the last table as it was and says why; the rest of the
    // app carries on.
    [RelayCommand(CanExecute = nameof(CanRun), IncludeCancelCommand = true)]
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("hunt run");
        (ErrorText, ErrorHint, IsRunning) = (string.Empty, string.Empty, true);
        string query = Query;
        HuntWindow window = Window;
        try
        {
            HuntResult result = await Runner().RunAsync(query, window, cancellationToken);
            ran = (query, window);
            Result = result;
            string rows = result.Took > TimeSpan.Zero
                ? AppTexts.HuntResultsTimed.FormatCount(result.Rows.Count, new TextValue("seconds", Math.Round(result.Took.TotalSeconds, 1)))
                : AppTexts.HuntResultsCount.FormatCount(result.Rows.Count);
            ResultText = string.Join(". ", [rows, .. result.Warnings]);
            Remember(query, AppTexts.HuntEarlierRows.FormatCount(result.Rows.Count), window);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            ErrorText = AppTexts.HuntStopped.Format();
            Remember(query, AppTexts.HuntEarlierStopped.Format(), window);
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            (ErrorText, ErrorHint) = (problem.Text, problem.Hint ?? string.Empty);
            Remember(query, AppTexts.HuntEarlierFailed.Format(), window);
        }
        finally
        {
            IsRunning = false;
        }
    }
}
