using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Approvals;

/// <summary>
/// The approvals page: the requests for a role, in every area, that PIM asks the signed-in
/// person to approve, read by the real reader. An area that cannot be read says why and leaves
/// the others; the rail says how many wait.
/// </summary>
public sealed partial class ApprovalsPageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(ApprovalsPageViewModel));
    private static readonly PimArea[] Areas = [PimArea.Azure, PimArea.Entra, PimArea.Groups];
    private readonly ProfileSession session;
    private readonly TimeProvider clock;

    /// <summary>Makes the page over a profile's session. Nothing is read until <see cref="RefreshCommand" /> runs.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">Tells the time.</param>
    public ApprovalsPageViewModel(ProfileSession session, TimeProvider clock)
        : base("approvals", AppTexts.ApprovalsName.Format())
    {
        this.session = session;
        this.clock = clock;
        CountText = AppTexts.ApprovalsNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => [new(AppTexts.PaletteApprovals.Format(), Name, this, RefreshCommand)];

    /// <summary>The requests waiting, oldest first: the one waiting longest is the one to look at first.</summary>
    public ObservableCollection<ApprovalRowViewModel> Rows { get; } = [];

    /// <summary>The areas that could not be read, and why.</summary>
    public ObservableCollection<string> Warnings { get; } = [];

    /// <summary>Whether an area could not be read.</summary>
    [ObservableProperty]
    public partial bool HasWarnings { get; private set; }

    /// <summary>Whether the requests are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>How many wait, in words.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether any wait.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>The request chosen, whose details are shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial ApprovalRowViewModel? Selected { get; set; }

    /// <summary>Whether a request is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>The decision open over the page, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDecision))]
    [NotifyCanExecuteChangedFor(nameof(ApproveTickedCommand), nameof(DenyTickedCommand))]
    public partial DecisionViewModel? Decision { get; private set; }

    /// <summary>Whether a decision is open.</summary>
    public bool HasDecision => Decision is not null;

    /// <summary>How many requests are ticked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTicked), nameof(SelectionText), nameof(ApproveTickedText), nameof(DenyTickedText))]
    [NotifyCanExecuteChangedFor(nameof(ApproveTickedCommand), nameof(DenyTickedCommand), nameof(ClearSelectionCommand))]
    public partial int TickedCount { get; private set; }

    /// <summary>Whether a request is ticked.</summary>
    public bool HasTicked => TickedCount > 0;

    /// <summary>How many are ticked, in words.</summary>
    public string SelectionText => AppTexts.ApprovalsSelected.FormatCount(TickedCount);

    /// <summary>The approve button's words for the ticked requests.</summary>
    public string ApproveTickedText => AppTexts.ApprovalsApproveTicked.FormatCount(TickedCount);

    /// <summary>The deny button's words for the ticked requests.</summary>
    public string DenyTickedText => AppTexts.ApprovalsDenyTicked.FormatCount(TickedCount);

    [RelayCommand]
    private void Approve(ApprovalRowViewModel? row) => OpenOne(row, PimDecision.Approve);

    [RelayCommand]
    private void Deny(ApprovalRowViewModel? row) => OpenOne(row, PimDecision.Deny);

    private bool CanDecideTicked() => HasTicked && Decision is null;

    [RelayCommand(CanExecute = nameof(CanDecideTicked))]
    private void ApproveTicked() => Open([.. Rows.Where(row => row.IsTicked)], PimDecision.Approve);

    [RelayCommand(CanExecute = nameof(CanDecideTicked))]
    private void DenyTicked() => Open([.. Rows.Where(row => row.IsTicked)], PimDecision.Deny);

    [RelayCommand]
    private void TickAll()
    {
        foreach (ApprovalRowViewModel row in Rows)
        {
            row.IsTicked = true;
        }
    }

    [RelayCommand(CanExecute = nameof(HasTicked))]
    private void ClearSelection()
    {
        foreach (ApprovalRowViewModel row in Rows)
        {
            row.IsTicked = false;
        }
    }

    private void OpenOne(ApprovalRowViewModel? row, PimDecision decision)
    {
        if ((row ?? Selected) is { } chosen)
        {
            Open([chosen], decision);
        }
    }

    // One decision at a time: a second is not opened over the first.
    private void Open(IReadOnlyList<ApprovalRowViewModel> rows, PimDecision decision)
    {
        if (Decision is null && rows.Count > 0)
        {
            Decision = new DecisionViewModel(rows, decision, session, clock, () => RefreshAsync(CancellationToken.None));
        }
    }

    // A decision being read or sent is let finish: it is closed once it has.
    [RelayCommand]
    private void CloseDecision()
    {
        if (Decision is { IsBusy: false })
        {
            Decision = null;
        }
    }

    // A click on the row chosen closes its details.
    [RelayCommand]
    private void Choose(ApprovalRowViewModel? row) => Selected = row == Selected ? null : row;

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("approvals refresh");
        IsLoading = true;
        try
        {
            ApprovalsRead[] reads = await Task.WhenAll(Areas.Select(area => session.Pim.ReadApprovalsAsync(area, cancellationToken)));
            Show(reads);
        }
        catch (OperationCanceledException)
        {
            // A read stopped is left as it was.
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void Show(IReadOnlyList<ApprovalsRead> reads)
    {
        DateTimeOffset now = clock.GetUtcNow();
        string? chosen = Selected?.Request.Id;

        // A request ticked stays ticked while it still waits.
        HashSet<string> ticked = [.. Rows.Where(row => row.IsTicked).Select(row => row.Request.Id)];
        foreach (ApprovalRowViewModel old in Rows)
        {
            old.PropertyChanged -= OnRowChanged;
        }

        Rows.Clear();
        foreach (PimRequest request in reads.SelectMany(read => read.Requests).OrderBy(request => request.Created ?? DateTimeOffset.MaxValue))
        {
            ApprovalRowViewModel row = new(request, now, clock.LocalTimeZone) { IsTicked = ticked.Contains(request.Id) };
            row.PropertyChanged += OnRowChanged;
            Rows.Add(row);
        }

        CountTicked();

        Warnings.Clear();
        foreach (ApprovalsRead read in reads.Where(read => read.Warning is not null))
        {
            string problem = string.Join(' ', new[] { read.Warning!.Text, read.Warning.Hint }.OfType<string>());
            Warnings.Add(AppTexts.PimWarning.Format(new TextValue("area", PimRoleRowViewModel.AreaName(read.Area)), new TextValue("problem", problem)));
        }

        HasWarnings = Warnings.Count > 0;
        HasRows = Rows.Count > 0;
        CountText = HasRows ? AppTexts.ApprovalsCount.FormatCount(Rows.Count) : AppTexts.ApprovalsNone.Format();
        Mark = HasRows ? PageMark.Attention : PageMark.None;
        MarkText = HasRows ? AppTexts.ApprovalsMark.Format(new TextValue("count", Rows.Count)) : string.Empty;

        // The request chosen stays chosen while it still waits.
        Selected = chosen is null ? null : Rows.FirstOrDefault(row => row.Request.Id == chosen);
    }

    private void OnRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ApprovalRowViewModel.IsTicked))
        {
            CountTicked();
        }
    }

    private void CountTicked() => TickedCount = Rows.Count(row => row.IsTicked);
}
