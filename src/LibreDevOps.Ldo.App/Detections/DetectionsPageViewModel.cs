using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;

namespace LibreDevOps.Ldo.App.Detections;

/// <summary>
/// The Detections page: the tenant's custom detection rules in Defender XDR, as
/// <c>ldo xdr detections list</c> and <c>show</c> give them, with those Defender turned off itself
/// flagged. Each rule can be seen as the YAML terraform-msgraph-xdr-custom-detection-rules reads,
/// as <c>show --yaml</c> writes it, copied or saved, and the rules shown exported into a folder,
/// one file each, as <c>export</c> writes them. It only reads the tenant.
/// </summary>
public sealed partial class DetectionsPageViewModel : PageViewModel, IPaletteActions
{
    private const int All = 0;
    private const int Enabled = 1;
    private const int Disabled = 2;
    private const int TurnedOff = 3;

    /// <summary>What the files say exported them.</summary>
    public const string Exporter = "ldo-dotnet";

    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(DetectionsPageViewModel));
    private readonly DetectionRuleReader reader;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private readonly IFileSaver saver;
    private readonly IFilePicker picker;
    private readonly Action<string>? openHunt;
    private IReadOnlyList<DetectionRule> all = [];

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    /// <param name="saver">Asks where to save a rule's YAML, and saves it.</param>
    /// <param name="picker">Asks which folder to export into.</param>
    /// <param name="openHunt">Opens a query on the Hunting page, when there is one.</param>
    public DetectionsPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy, IFileSaver saver, IFilePicker picker, Action<string>? openHunt = null)
        : base("detections", AppTexts.DetectionsName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        reader = session.DetectionRules;
        this.clock = clock;
        this.copy = copy;
        this.saver = saver;
        this.picker = picker;
        this.openHunt = openHunt;
        Statuses = Choice.Siblings(
            new Choice(All, AppTexts.DetectionsStatusAll.Format()) { IsChosen = true },
            new Choice(Enabled, AppTexts.DetectionsStatusEnabled.Format()),
            new Choice(Disabled, AppTexts.DetectionsStatusDisabled.Format()),
            new Choice(TurnedOff, AppTexts.DetectionsStatusAuto.Format()));
        CountText = AppTexts.DetectionsNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteDetections.Format(), Name, this, ReadCommand),
    ];

    /// <summary>Which statuses are shown.</summary>
    public IReadOnlyList<Choice> Statuses { get; }

    /// <summary>Words every rule shown must hold.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>The rules shown.</summary>
    public ObservableCollection<DetectionRowViewModel> Rows { get; } = [];

    /// <summary>Whether there are rules to show.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial bool HasRows { get; private set; }

    /// <summary>The rule chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    [NotifyCanExecuteChangedFor(nameof(OpenHuntCommand))]
    public partial DetectionRowViewModel? Selected { get; private set; }

    /// <summary>Whether a rule is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>Whether a query can be opened on the Hunting page.</summary>
    public bool CanOpenHunt => openHunt is not null;

    /// <summary>Whether the YAML keeps each rule's id, so that terraform import lines up.</summary>
    [ObservableProperty]
    public partial bool KeepIds { get; set; } = true;

    /// <summary>Whether an export overwrites files already there.</summary>
    [ObservableProperty]
    public partial bool Overwrite { get; set; }

    /// <summary>The chosen rule as YAML, or empty.</summary>
    [ObservableProperty]
    public partial string YamlText { get; private set; } = string.Empty;

    /// <summary>What to review in the chosen rule's YAML.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    public partial IReadOnlyList<string> Notes { get; private set; } = [];

    /// <summary>Whether the chosen rule's YAML has something to review.</summary>
    public bool HasNotes => Notes.Count > 0;

    /// <summary>How many rules were read, by status, and how many are shown.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>The rules Defender turned off itself, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNote))]
    public partial string NoteText { get; private set; } = string.Empty;

    /// <summary>Whether there is a note.</summary>
    public bool HasNote => NoteText.Length > 0;

    /// <summary>What the last export did, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExported))]
    public partial string ExportedText { get; private set; } = string.Empty;

    /// <summary>Whether there was an export.</summary>
    public bool HasExported => ExportedText.Length > 0;

    /// <summary>Whether rules are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why the rules could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Reads every rule the sign-in can see.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand]
    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("xdr detections list");
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            all = await reader.ListAsync(cancellationToken);
            Show();
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            WarningText = string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ChooseStatus(Choice? choice)
    {
        if (choice is null || choice.IsChosen)
        {
            choice?.IsChosen = true;
            return;
        }

        foreach (Choice status in Statuses)
        {
            status.IsChosen = ReferenceEquals(status, choice);
        }

        Show();
    }

    /// <summary>Chooses a rule to see the rest of it, or closes it when it is chosen again.</summary>
    /// <param name="row">The rule.</param>
    [RelayCommand]
    private void Choose(DetectionRowViewModel? row) => Selected = ReferenceEquals(row, Selected) ? null : row;

    /// <summary>Puts the chosen rule's query on the clipboard.</summary>
    [RelayCommand]
    private void CopyQuery()
    {
        if (Selected is { } row)
        {
            Copied(row.Query, AppTexts.DetectionsQueryCopied);
        }
    }

    /// <summary>Opens the chosen rule's query on the Hunting page, to run it there.</summary>
    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void OpenHunt()
    {
        if (Selected is { } row)
        {
            openHunt?.Invoke(row.Query);
        }
    }

    /// <summary>Puts the chosen rule's YAML on the clipboard.</summary>
    [RelayCommand]
    private void CopyYaml()
    {
        if (Selected is not null)
        {
            Copied(YamlText, AppTexts.DetectionsYamlCopied);
        }
    }

    /// <summary>Asks where to save the chosen rule's YAML, and saves it.</summary>
    [RelayCommand]
    private void SaveYaml()
    {
        if (Selected is not { } row)
        {
            return;
        }

        ExportedRule exported = DetectionExport.Export(row.Rule.Raw, KeepIds, clock.GetUtcNow(), Exporter);
        string name = exported.Path[(exported.Path.LastIndexOf('/') + 1)..];
        SaveOutcome outcome = saver.Save(new FileOffer(name, AppTexts.DetectionsYamlKind.Format(), "yaml", exported.Text));
        if (outcome != SaveOutcome.Cancelled)
        {
            bool saved = outcome == SaveOutcome.Saved;
            Toast(new ToastEventArgs((saved ? AppTexts.DetectionsYamlSaved : AppTexts.DetectionsYamlNotSaved).Format(), !saved));
        }
    }

    /// <summary>Asks which folder to export into, and writes the rules shown there, one file each in a folder for its tactic.</summary>
    [RelayCommand(CanExecute = nameof(HasRows))]
    private void Export()
    {
        if (picker.PickFolder(AppTexts.DetectionsExportTitle.Format()) is not { } folder)
        {
            return;
        }

        using RootSpan command = Spans.StartRoot("xdr detections export");
        IReadOnlyList<ExportedRule> exported = DetectionExport.ExportAll(Rows.Select(row => row.Rule.Raw), KeepIds, clock.GetUtcNow(), Exporter);
        try
        {
            IReadOnlyList<WrittenRule> written = DetectionFiles.WriteAll(exported, folder, Overwrite);
            ExportedText = Summary(written, folder);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ExportedText = AppTexts.DetectionsExportFailed.Format(new TextValue("folder", folder), new TextValue("reason", error.Message));
        }
    }

    partial void OnFilterTextChanged(string value) => Show();

    partial void OnSelectedChanged(DetectionRowViewModel? value) => ShowYaml();

    partial void OnKeepIdsChanged(bool value) => ShowYaml();

    private bool CanOpen() => openHunt is not null && Selected is not null;

    private void Copied(string text, TextEntry done) =>
        Toast(copy(text)
            ? new ToastEventArgs(done.Format(), false)
            : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));

    // The chosen rule as the module's YAML, with the time of the export as now.
    private void ShowYaml()
    {
        if (Selected is not { } row)
        {
            YamlText = string.Empty;
            Notes = [];
            return;
        }

        ExportedRule exported = DetectionExport.Export(row.Rule.Raw, KeepIds, clock.GetUtcNow(), Exporter);
        YamlText = exported.Text;
        Notes = exported.Notes;
    }

    private static string Summary(IReadOnlyList<WrittenRule> written, string folder)
    {
        int wrote = written.Count(item => item.Result == WriteResult.Written);
        List<string> parts = [AppTexts.DetectionsWrote.FormatCount(written.Count, new TextValue("written", wrote), new TextValue("folder", folder))];
        int review = written.Count(item => item.Result == WriteResult.Written && item.Exported.Notes.Count > 0);
        int kept = written.Count(item => item.Result == WriteResult.Kept);
        int refused = written.Count(item => item.Result == WriteResult.Refused);
        if (review > 0)
        {
            parts.Add(AppTexts.DetectionsToReview.FormatCount(review));
        }

        if (kept > 0)
        {
            parts.Add(AppTexts.DetectionsKept.FormatCount(kept));
        }

        if (refused > 0)
        {
            parts.Add(AppTexts.DetectionsRefused.FormatCount(refused));
        }

        return string.Join(' ', parts);
    }

    // Shows what was read through the status and the words typed; the chosen one stays chosen if shown.
    private void Show()
    {
        DateTimeOffset now = clock.GetUtcNow();
        int status = Statuses.First(choice => choice.IsChosen).Value;
        string[] words = FilterText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? chosen = Selected?.Id;
        List<DetectionRowViewModel> rows = [.. all.Select(rule => new DetectionRowViewModel(rule, now, clock.LocalTimeZone))];
        Rows.Clear();
        foreach (DetectionRowViewModel row in rows.Where(row => Shows(row, status) && words.All(row.Holds)))
        {
            Rows.Add(row);
        }

        Selected = Rows.FirstOrDefault(row => row.Id == chosen);
        HasRows = Rows.Count > 0;
        int off = rows.Count(row => row.IsAutoDisabled);
        CountText = AppTexts.DetectionsCount.FormatCount(
            rows.Count,
            new TextValue("enabled", rows.Count(row => row.StatusKey == "ENABLED")),
            new TextValue("disabled", rows.Count(row => row.StatusKey == "DISABLED")),
            new TextValue("auto", off),
            new TextValue("shown", Rows.Count));
        NoteText = off > 0 ? AppTexts.DetectionsAutoNote.FormatCount(off) : string.Empty;
        Mark = off > 0 ? PageMark.Attention : PageMark.None;
        MarkText = off > 0 ? AppTexts.DetectionsMark.FormatCount(off) : string.Empty;
    }

    private static bool Shows(DetectionRowViewModel row, int status) => status switch
    {
        Enabled => row.StatusKey == "ENABLED",
        Disabled => row.StatusKey == "DISABLED",
        TurnedOff => row.StatusKey == "AUTO",
        _ => true,
    };
}
