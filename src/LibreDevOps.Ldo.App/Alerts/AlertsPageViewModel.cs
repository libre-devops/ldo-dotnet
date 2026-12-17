using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Alerts;

/// <summary>
/// The Alerts page: the tenant's alerts in Defender for Endpoint over the last day, week or month,
/// the newest first, as <c>ldo xdr alerts</c> lists them. Open ones are shown unless resolved ones
/// are asked for too, at or above a severity, and narrowed by words typed. Choose one to see the
/// rest of it. It only reads.
/// </summary>
public sealed partial class AlertsPageViewModel : PageViewModel, IPaletteActions, IFollowsStep
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(AlertsPageViewModel));
    private readonly AlertReader reader;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private IReadOnlyList<MachineAlert> all = [];
    private bool capped;

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public AlertsPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy)
        : base("alerts", AppTexts.AlertsName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        reader = session.Alerts;
        this.clock = clock;
        this.copy = copy;
        Windows = Choice.Siblings(new Choice(1, AppTexts.AlertsWindowDay.Format()), new Choice(7, AppTexts.AlertsWindowWeek.Format()) { IsChosen = true }, new Choice(30, AppTexts.AlertsWindowMonth.Format()));
        Severities = Choice.Siblings(new Choice(-1, AppTexts.AlertsSeverityAny.Format()) { IsChosen = true }, new Choice(DefenderSeverity.Rank("Medium"), AppTexts.AlertsSeverityMedium.Format()), new Choice(DefenderSeverity.Rank("High"), AppTexts.AlertsSeverityHigh.Format()));
        CountText = AppTexts.AlertsNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteAlerts.Format(), Name, this, ReadCommand),
    ];

    /// <summary>How far back: a day, a week or a month.</summary>
    public IReadOnlyList<Choice> Windows { get; }

    /// <summary>The lowest severity shown.</summary>
    public IReadOnlyList<Choice> Severities { get; }

    /// <summary>Whether resolved alerts are shown too.</summary>
    [ObservableProperty]
    public partial bool IncludeResolved { get; set; }

    /// <summary>Words every alert shown must hold, in its title, device, category, incident or techniques.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>The alerts shown.</summary>
    public ObservableCollection<AlertRowViewModel> Rows { get; } = [];

    /// <summary>Whether there are alerts to show.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>The alert chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial AlertRowViewModel? Selected { get; private set; }

    /// <summary>Whether an alert is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>How many were read, how many are open, and how many are shown.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether alerts are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why the alerts could not be read, or that not all were, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Reads the alerts raised over the window chosen.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand]
    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("xdr alerts");
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            AlertList read = await reader.ReadAsync(TimeSpan.FromDays(Chosen(Windows)), cancellationToken);
            (all, capped) = (read.Alerts, read.Capped);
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
    private async Task ChooseWindowAsync(Choice? choice)
    {
        if (Choose(Windows, choice))
        {
            await ReadAsync(CancellationToken.None);
        }
    }

    [RelayCommand]
    private void ChooseSeverity(Choice? choice)
    {
        if (Choose(Severities, choice))
        {
            Show();
        }
    }

    /// <inheritdoc />
    public void Follow(RunbookStep origin)
    {
        if (origin is not AlertsStep alerts)
        {
            return;
        }

        int days = (int)Math.Ceiling(HuntWindows.Length(alerts.Window).TotalDays);
        _ = Choose(Windows, Windows.FirstOrDefault(choice => choice.Value >= days) ?? Windows[^1]);
        // Any is below every severity, so a step from low or from none shows them all.
        int rank = DefenderSeverity.Rank(alerts.Severity);
        _ = Choose(Severities, Severities.Last(choice => choice.Value <= rank));
        IncludeResolved = !alerts.OpenOnly;
        FilterText = string.Empty;
        ReadCommand.Execute(null);
    }

    /// <summary>Chooses an alert to see the rest of it, or closes it when it is chosen again.</summary>
    /// <param name="row">The alert.</param>
    [RelayCommand]
    private void Choose(AlertRowViewModel? row) => Selected = ReferenceEquals(row, Selected) ? null : row;

    /// <summary>Puts the chosen alert's id on the clipboard.</summary>
    [RelayCommand]
    private void CopyId()
    {
        if (Selected is { } row)
        {
            Toast(copy(row.Id)
                ? new ToastEventArgs(AppTexts.AlertsIdCopied.Format(), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    partial void OnIncludeResolvedChanged(bool value) => Show();

    partial void OnFilterTextChanged(string value) => Show();

    private static int Chosen(IReadOnlyList<Choice> choices) => choices.First(choice => choice.IsChosen).Value;

    // Chooses one of the chips, saying whether that changed which.
    private static bool Choose(IReadOnlyList<Choice> choices, Choice? chosen)
    {
        if (chosen is null)
        {
            return false;
        }

        bool changed = !chosen.IsChosen;
        foreach (Choice choice in choices)
        {
            choice.IsChosen = ReferenceEquals(choice, chosen);
        }

        return changed;
    }

    // Shows what was read through the choices: open ones unless resolved are asked for, at or
    // above the severity, holding every word typed. The chosen alert stays chosen if it is shown.
    private void Show()
    {
        DateTimeOffset now = clock.GetUtcNow();
        int floor = Chosen(Severities);
        string[] words = FilterText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? chosen = Selected?.Id;
        Rows.Clear();
        foreach (MachineAlert alert in all.Where(alert => (IncludeResolved || !alert.IsResolved) && DefenderSeverity.Rank(alert.Severity) >= floor))
        {
            AlertRowViewModel row = new(alert, now, clock.LocalTimeZone);
            if (words.All(row.Holds))
            {
                Rows.Add(row);
            }
        }

        Selected = Rows.FirstOrDefault(row => row.Id == chosen);
        HasRows = Rows.Count > 0;
        int open = all.Count(alert => !alert.IsResolved);
        string days = Windows.First(choice => choice.IsChosen).Text;
        CountText = AppTexts.AlertsCount.FormatCount(all.Count, new TextValue("open", open), new TextValue("window", days), new TextValue("shown", Rows.Count));
        WarningText = capped ? AppTexts.AlertsCapped.Format(new TextValue("most", AlertReader.Most)) : string.Empty;
        int urgent = all.Count(alert => !alert.IsResolved && DefenderSeverity.Rank(alert.Severity) >= DefenderSeverity.Rank("High"));
        Mark = urgent > 0 ? PageMark.Attention : PageMark.None;
        MarkText = urgent > 0 ? AppTexts.AlertsMark.FormatCount(urgent) : string.Empty;
    }
}
