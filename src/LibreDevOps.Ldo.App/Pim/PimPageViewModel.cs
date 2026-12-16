using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>
/// The PIM page: the person's roles in the three areas, read by the real reader, each with the
/// action it offers. An area that cannot be read says why and leaves the others.
/// </summary>
public sealed partial class PimPageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(PimPageViewModel));

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => [new(AppTexts.PalettePim.Format(), Name, this, RefreshCommand)];

    private static readonly PimArea[] Areas = [PimArea.Entra, PimArea.Azure, PimArea.Groups];
    private readonly ProfileSession session;
    private readonly TimeProvider clock;
    private List<PimRoleRowViewModel> all = [];

    /// <summary>Makes the page over a profile's session. Nothing is read until <see cref="RefreshCommand" /> runs.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">Tells the time.</param>
    public PimPageViewModel(ProfileSession session, TimeProvider clock)
        : base("pim", AppTexts.PimName.Format())
    {
        this.session = session;
        this.clock = clock;
        FilterText = string.Empty;
        EligibleText = AppTexts.PimCountEligible.FormatCount(0);
        ActiveText = AppTexts.PimCountActive.FormatCount(0);
    }

    /// <summary>The roles the filter lets through.</summary>
    public ObservableCollection<PimRoleRowViewModel> Rows { get; } = [];

    /// <summary>The areas that could not be read, and why.</summary>
    public ObservableCollection<string> Warnings { get; } = [];

    /// <summary>Whether an area could not be read.</summary>
    [ObservableProperty]
    public partial bool HasWarnings { get; set; }

    /// <summary>Whether the roles are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    /// <summary>How many roles can be activated, in words.</summary>
    [ObservableProperty]
    public partial string EligibleText { get; set; }

    /// <summary>How many roles are active, in words.</summary>
    [ObservableProperty]
    public partial string ActiveText { get; set; }

    /// <summary>What the person typed in the filter box. A role stays when its name, its area or its scope holds the text.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; }

    /// <summary>The activation or deactivation being asked for, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRequest))]
    public partial PimRequestViewModel? Request { get; set; }

    /// <summary>Whether a request is open.</summary>
    public bool HasRequest => Request is not null;

    partial void OnFilterTextChanged(string value) => Filter();

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("pim refresh");
        IsLoading = true;
        try
        {
            AreaRead[] reads = await Task.WhenAll(Areas.Select(area => session.Pim.ReadAreaAsync(area, cancellationToken)));
            DateTimeOffset now = clock.GetUtcNow();
            all = [.. reads.SelectMany(read => read.Roles).Select(role => new PimRoleRowViewModel(role, now))];
            Warnings.Clear();
            foreach (AreaRead read in reads.Where(read => read.Warning is not null))
            {
                string problem = string.Join(' ', new[] { read.Warning!.Text, read.Warning.Hint }.OfType<string>());
                Warnings.Add(AppTexts.PimWarning.Format(new TextValue("area", PimRoleRowViewModel.AreaName(read.Area)), new TextValue("problem", problem)));
            }

            HasWarnings = Warnings.Count > 0;
            EligibleText = AppTexts.PimCountEligible.FormatCount(all.Count(row => row.State == PimRowState.Eligible));
            ActiveText = AppTexts.PimCountActive.FormatCount(all.Count(row => row.IsActive));
            Filter();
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

    [RelayCommand]
    private void Act(PimRoleRowViewModel row)
    {
        if (row.CanAct && Request?.CanClose != false)
        {
            Request = new PimRequestViewModel(row, session, clock, SentAsync);
        }
    }

    // Each role sent for gets a note in the corner, so the outcome is seen from any page.
    private Task SentAsync()
    {
        foreach (PlanLineViewModel line in Request?.Lines.Where(line => line.IsFinished && line.Tone != LineTone.Quiet) ?? [])
        {
            Toast(new ToastEventArgs(AppTexts.PimToast.Format(new TextValue("role", line.Name), new TextValue("result", line.What)), line.Tone == LineTone.Problem));
        }

        return RefreshCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private void CloseRequest()
    {
        if (Request?.CanClose != false)
        {
            Request = null;
        }
    }

    private void Filter()
    {
        string wanted = FilterText.Trim();
        Rows.Clear();
        foreach (PimRoleRowViewModel row in all.Where(row => wanted.Length == 0 || Holds(row.Role, wanted) || Holds(row.Scope, wanted) || Holds(row.AreaText, wanted)))
        {
            Rows.Add(row);
        }
    }

    private static bool Holds(string text, string wanted) => text.Contains(wanted, StringComparison.OrdinalIgnoreCase);
}
