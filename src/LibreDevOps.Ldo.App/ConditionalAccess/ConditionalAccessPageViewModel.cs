using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;

namespace LibreDevOps.Ldo.App.ConditionalAccess;

/// <summary>
/// The Conditional Access page: every policy in the tenant, as <c>ldo entra ca-policies</c> lists
/// them, narrowed by state and by words typed, with those changed in the last week marked (a
/// policy changed without warning is worth a look). Choose one to see all of it, with names read
/// for its users, groups, roles, apps and locations. It only reads.
/// </summary>
public sealed partial class ConditionalAccessPageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(ConditionalAccessPageViewModel));
    private readonly ConditionalAccessReader reader;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private List<ConditionalAccessRowViewModel> all = [];

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public ConditionalAccessPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy)
        : base("conditional-access", AppTexts.CaName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        reader = session.ConditionalAccess;
        this.clock = clock;
        this.copy = copy;
        States = Choice.Siblings(
            new Choice(-1, AppTexts.CaStateAll.Format()) { IsChosen = true },
            new Choice((int)PolicyState.On, AppTexts.CaStateOn.Format()),
            new Choice((int)PolicyState.ReportOnly, AppTexts.CaStateReport.Format()),
            new Choice((int)PolicyState.Off, AppTexts.CaStateOff.Format()));
        CountText = AppTexts.CaNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteCa.Format(), Name, this, ReadCommand),
    ];

    /// <summary>Which states are shown.</summary>
    public IReadOnlyList<Choice> States { get; }

    /// <summary>Words every policy shown must hold.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>The policies shown.</summary>
    public ObservableCollection<ConditionalAccessRowViewModel> Rows { get; } = [];

    /// <summary>Whether there are policies to show.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>The policy chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial ConditionalAccessRowViewModel? Selected { get; private set; }

    /// <summary>Whether a policy is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>How many were read, in each state, and how many are shown.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether the policies are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why the policies could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Whether names are being read for the chosen policy, or which could not be, or empty.</summary>
    [ObservableProperty]
    public partial string NamesText { get; private set; } = string.Empty;

    /// <summary>Reads every Conditional Access policy.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand]
    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("entra ca-policies");
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            IReadOnlyList<ConditionalAccessPolicy> policies = await reader.PoliciesAsync(cancellationToken);
            DateTimeOffset now = clock.GetUtcNow();
            all = [.. policies.Select(policy => new ConditionalAccessRowViewModel(policy, now, clock.LocalTimeZone))];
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
    private void ChooseState(Choice? choice)
    {
        if (choice is null || choice.IsChosen)
        {
            choice?.IsChosen = true;
            return;
        }

        foreach (Choice state in States)
        {
            state.IsChosen = ReferenceEquals(state, choice);
        }

        Show();
    }

    /// <summary>Chooses a policy to see all of it, reading names for its ids, or closes it when chosen again.</summary>
    /// <param name="row">The policy.</param>
    /// <param name="cancellationToken">Stops reading the names.</param>
    /// <returns>When its names are read.</returns>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ChooseAsync(ConditionalAccessRowViewModel? row, CancellationToken cancellationToken)
    {
        Selected = ReferenceEquals(row, Selected) ? null : row;
        NamesText = string.Empty;
        if (Selected is not { } chosen)
        {
            return;
        }

        NamesText = AppTexts.CaNaming.Format();
        string said;
        try
        {
            PolicyNames names = await reader.NamesAsync(chosen.Policy, cancellationToken);
            chosen.ShowNames(names);
            said = names.Unread.Count > 0
                ? AppTexts.CaNamesUnread.Format(new TextValue("kinds", string.Join(", ", names.Unread.Select(KindName))))
                : string.Empty;
        }
        catch (LdoException error)
        {
            said = Problem.From(error).Text;
        }

        // Another policy may have been chosen while these names were read: its own read says.
        if (ReferenceEquals(Selected, chosen))
        {
            NamesText = said;
        }
    }

    /// <summary>Puts the chosen policy's id on the clipboard.</summary>
    [RelayCommand]
    private void CopyId()
    {
        if (Selected is { } row)
        {
            Toast(copy(row.Id)
                ? new ToastEventArgs(AppTexts.CaIdCopied.Format(), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    partial void OnFilterTextChanged(string value) => Show();

    private static string KindName(PolicyNameKind kind) => (kind switch
    {
        PolicyNameKind.People => AppTexts.CaKindPeople,
        PolicyNameKind.Roles => AppTexts.CaKindRoles,
        PolicyNameKind.Apps => AppTexts.CaKindApps,
        PolicyNameKind.Locations => AppTexts.CaKindLocations,
        _ => AppTexts.CaKindLocations,
    }).Format();

    // Shows what was read through the state and the words typed; the chosen one stays chosen if shown.
    private void Show()
    {
        int state = States.First(choice => choice.IsChosen).Value;
        string[] words = FilterText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Rows.Clear();
        foreach (ConditionalAccessRowViewModel row in all.Where(row => (state < 0 || (int)row.Policy.State == state) && words.All(row.Holds)))
        {
            Rows.Add(row);
        }

        if (Selected is { } chosen && !Rows.Contains(chosen))
        {
            Selected = null;
            NamesText = string.Empty;
        }

        HasRows = Rows.Count > 0;
        CountText = AppTexts.CaCount.FormatCount(
            all.Count,
            new TextValue("on", all.Count(row => row.Policy.State == PolicyState.On)),
            new TextValue("report", all.Count(row => row.Policy.State == PolicyState.ReportOnly)),
            new TextValue("off", all.Count(row => row.Policy.State == PolicyState.Off)),
            new TextValue("shown", Rows.Count));
        int recent = all.Count(row => row.IsRecent);
        Mark = recent > 0 ? PageMark.Attention : PageMark.None;
        MarkText = recent > 0 ? AppTexts.CaMark.FormatCount(recent) : string.Empty;
    }
}
