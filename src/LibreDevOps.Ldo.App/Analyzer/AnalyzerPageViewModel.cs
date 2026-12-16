using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Analyzer;

namespace LibreDevOps.Ldo.App.Analyzer;

/// <summary>
/// The Analyzer page: what MDE Client Analyzer results found, device by device, as
/// <c>ldo xdr analyzer</c> shows them: each device's findings, errors first, or its facts. The
/// results are files the analyzer wrote, opened or dropped here, and read on this computer:
/// nothing is sent, and no sign-in is needed.
/// </summary>
public sealed partial class AnalyzerPageViewModel : PageViewModel, IPaletteActions
{
    private const int Findings = 0;
    private const int Facts = 1;
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(AnalyzerPageViewModel));
    private readonly IFilePicker picker;
    private readonly Func<string, bool> copy;
    private readonly Func<string, AnalyzerReport> read;

    /// <summary>Makes the page.</summary>
    /// <param name="picker">Asks which results to open.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    /// <param name="read">Reads a result from a path; <see cref="AnalyzerReader.Read"/> unless a test says otherwise.</param>
    public AnalyzerPageViewModel(IFilePicker picker, Func<string, bool> copy, Func<string, AnalyzerReport>? read = null)
        : base("analyzer", AppTexts.AnalyzerName.Format())
    {
        this.picker = picker;
        this.copy = copy;
        this.read = read ?? AnalyzerReader.Read;
        Views = Choice.Siblings(
            new Choice(Findings, AppTexts.AnalyzerViewFindings.Format()) { IsChosen = true },
            new Choice(Facts, AppTexts.AnalyzerViewFacts.Format()));

        // How many of the severities, worst first, are kept: as the CLI's --severity.
        Severities = Choice.Siblings(
            new Choice(3, AppTexts.AnalyzerSeverityAll.Format()) { IsChosen = true },
            new Choice(2, AppTexts.AnalyzerSeverityWarnings.Format()),
            new Choice(1, AppTexts.AnalyzerSeverityErrors.Format()));
        CountText = AppTexts.AnalyzerNothing.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteAnalyzer.Format(), Name, this, OpenCommand),
    ];

    /// <summary>Whether findings or facts are shown.</summary>
    public IReadOnlyList<Choice> Views { get; }

    /// <summary>The least severity shown.</summary>
    public IReadOnlyList<Choice> Severities { get; }

    /// <summary>The devices whose results are open.</summary>
    public ObservableCollection<AnalyzerDeviceViewModel> Devices { get; } = [];

    /// <summary>Whether a result is open.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoDevices))]
    public partial bool HasDevices { get; private set; }

    /// <summary>Whether no result is open, for the place to drop them.</summary>
    public bool HasNoDevices => !HasDevices;

    /// <summary>The device whose rows alone are shown, or null for every device's.</summary>
    [ObservableProperty]
    public partial AnalyzerDeviceViewModel? Device { get; private set; }

    /// <summary>Words every row shown must hold.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>Whether findings are shown, rather than facts.</summary>
    [ObservableProperty]
    public partial bool ShowsFindings { get; private set; } = true;

    /// <summary>The findings shown.</summary>
    public ObservableCollection<AnalyzerFindingRowViewModel> FindingRows { get; } = [];

    /// <summary>The facts shown.</summary>
    public ObservableCollection<AnalyzerFactRowViewModel> FactRows { get; } = [];

    /// <summary>Whether there are findings to show.</summary>
    [ObservableProperty]
    public partial bool HasFindings { get; private set; }

    /// <summary>Whether there are facts to show.</summary>
    [ObservableProperty]
    public partial bool HasFacts { get; private set; }

    /// <summary>The finding chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial AnalyzerFindingRowViewModel? Selected { get; private set; }

    /// <summary>Whether a finding is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>How many devices, what they found, and how many rows are shown.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether results are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Which results could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Reads results from paths, files or folders, as they are dropped on the page; one opened again replaces what it said before.</summary>
    /// <param name="paths">The paths.</param>
    /// <returns>When they are read.</returns>
    public async Task OpenAsync(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        using RootSpan command = Spans.StartRoot("xdr analyzer");
        IsLoading = true;
        List<string> problems = [];
        try
        {
            foreach (string path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                // A result can be a large zip: read it away from the window.
                try
                {
                    AnalyzerReport report = await Task.Run(() => read(path));
                    Keep(report, path);
                }
                catch (LdoException error)
                {
                    Problem problem = Problem.From(error);
                    problems.Add(string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()));
                }
            }
        }
        finally
        {
            IsLoading = false;
        }

        WarningText = string.Join(' ', problems.Select(problem => AppTexts.AnalyzerUnreadable.Format(new TextValue("problem", problem))));
        Show();
    }

    /// <summary>Shows results already read, such as the made-up tenant's.</summary>
    /// <param name="reports">The results, each with where it came from.</param>
    public void Add(IEnumerable<(AnalyzerReport Report, string Path)> reports)
    {
        ArgumentNullException.ThrowIfNull(reports);
        foreach ((AnalyzerReport report, string path) in reports)
        {
            Keep(report, path);
        }

        Show();
    }

    /// <summary>Asks which results to open, and reads them.</summary>
    /// <returns>When they are read.</returns>
    [RelayCommand]
    private Task OpenAsync()
    {
        IReadOnlyList<string> chosen = picker.PickToOpen(new FilePick(AppTexts.AnalyzerPickTitle.Format(), AppTexts.AnalyzerPickKind.Format(), ["*.zip", "*.xml"]));
        return chosen.Count > 0 ? OpenAsync(chosen) : Task.CompletedTask;
    }

    /// <summary>Reads the results dropped on the page.</summary>
    /// <param name="paths">The files and folders dropped.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand]
    private Task DropAsync(IReadOnlyList<string>? paths) => paths is { Count: > 0 } ? OpenAsync(paths) : Task.CompletedTask;

    /// <summary>Closes every result.</summary>
    [RelayCommand]
    private void Clear()
    {
        Devices.Clear();
        Device = null;
        WarningText = string.Empty;
        Show();
    }

    [RelayCommand]
    private void ChooseView(Choice? choice)
    {
        if (Pick(Views, choice))
        {
            ShowsFindings = choice!.Value == Findings;
            Show();
        }
    }

    [RelayCommand]
    private void ChooseSeverity(Choice? choice)
    {
        if (Pick(Severities, choice))
        {
            Show();
        }
    }

    /// <summary>Shows one device's rows alone, or every device's when it is chosen again.</summary>
    /// <param name="device">The device.</param>
    [RelayCommand]
    private void ChooseDevice(AnalyzerDeviceViewModel? device)
    {
        Device = ReferenceEquals(device, Device) ? null : device;
        Show();
    }

    /// <summary>Chooses a finding to see the rest of it, or closes it when it is chosen again.</summary>
    /// <param name="row">The finding.</param>
    [RelayCommand]
    private void Choose(AnalyzerFindingRowViewModel? row) => Selected = ReferenceEquals(row, Selected) ? null : row;

    /// <summary>Puts the chosen finding on the clipboard, with what to do about it.</summary>
    [RelayCommand]
    private void CopyFinding()
    {
        if (Selected is { } row)
        {
            Toast(copy(row.AsText)
                ? new ToastEventArgs(AppTexts.AnalyzerCopied.Format(), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    partial void OnFilterTextChanged(string value) => Show();

    // Chooses one of a set of chips; false when there is nothing to change.
    private static bool Pick(IReadOnlyList<Choice> choices, Choice? choice)
    {
        if (choice is null || choice.IsChosen)
        {
            choice?.IsChosen = true;
            return false;
        }

        foreach (Choice each in choices)
        {
            each.IsChosen = ReferenceEquals(each, choice);
        }

        return true;
    }

    // A result opened again takes the place of what it said before, where it was in the list.
    private void Keep(AnalyzerReport report, string path)
    {
        AnalyzerDeviceViewModel device = new(report, path);
        int at = Devices.Select(each => each.Path).ToList().FindIndex(each => string.Equals(each, path, StringComparison.OrdinalIgnoreCase));
        if (at < 0)
        {
            Devices.Add(device);
            return;
        }

        if (ReferenceEquals(Devices[at], Device))
        {
            Device = device;
        }

        Devices[at] = device;
    }

    // Shows the open results through the view, the severity, the device and the words typed.
    private void Show()
    {
        string[] words = FilterText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        int kept = Severities.First(choice => choice.IsChosen).Value;
        List<AnalyzerDeviceViewModel> shown = [.. Devices.Where(device => Device is null || ReferenceEquals(device, Device))];
        AnalyzerFinding? chosen = Selected?.Finding;
        FindingRows.Clear();
        FactRows.Clear();
        IEnumerable<AnalyzerFindingRowViewModel> findings = shown.SelectMany(device => device.Report.Findings
            .Where(finding => finding.Rank < kept)
            .Select(finding => new AnalyzerFindingRowViewModel(device.Host, finding)));
        foreach (AnalyzerFindingRowViewModel row in findings.Where(row => words.All(row.Holds)))
        {
            FindingRows.Add(row);
        }

        IEnumerable<AnalyzerFactRowViewModel> facts = shown.SelectMany(device => device.Report.Facts.Select(fact => new AnalyzerFactRowViewModel(device.Host, fact)));
        foreach (AnalyzerFactRowViewModel row in facts.Where(row => words.All(row.Holds)))
        {
            FactRows.Add(row);
        }

        Selected = FindingRows.FirstOrDefault(row => ReferenceEquals(row.Finding, chosen));
        HasDevices = Devices.Count > 0;
        HasFindings = ShowsFindings && FindingRows.Count > 0;
        HasFacts = !ShowsFindings && FactRows.Count > 0;
        CountText = HasDevices
            ? AppTexts.AnalyzerCount.FormatCount(
                Devices.Count,
                new TextValue("errors", Devices.Sum(device => device.Errors)),
                new TextValue("warnings", Devices.Sum(device => device.Warnings)),
                new TextValue("shown", ShowsFindings ? FindingRows.Count : FactRows.Count))
            : AppTexts.AnalyzerNothing.Format();
        int troubled = Devices.Count(device => device.HasErrors || device.HasWarnings);
        Mark = troubled > 0 ? PageMark.Attention : PageMark.None;
        MarkText = troubled > 0 ? AppTexts.AnalyzerMark.FormatCount(troubled) : string.Empty;
    }
}
