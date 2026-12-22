using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text;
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
public sealed partial class PimPageViewModel : PageViewModel, IPaletteActions, IDisposable
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(PimPageViewModel));

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => [new(AppTexts.PalettePim.Format(), Name, this, RefreshCommand)];

    // Read in this order; shown grouped in the order Azure, Entra, Groups.
    private static readonly PimArea[] Areas = [PimArea.Entra, PimArea.Azure, PimArea.Groups];
    private static readonly PimArea[] Shown = [PimArea.Azure, PimArea.Entra, PimArea.Groups];
    private readonly ProfileSession session;
    private readonly TimeProvider clock;
    private readonly PimEndingWatch endings;
    private List<PimRoleRowViewModel> all = [];
    private readonly HashSet<PimArea> folded = [];

    // Each tab keeps its own filter, chips and Permanent only while the app runs.
    private readonly Dictionary<PimTab, TabChoice> choices = new()
    {
        [PimTab.Eligible] = new(),
        [PimTab.Active] = new(),
        [PimTab.Pending] = new(),
    };

    private readonly Func<string, bool> copy;

    // A role's settings, read once a session when it is first chosen; a refresh reads them again.
    private readonly Dictionary<RoleKey, PimSettings> settingsRead = [];

    private IReadOnlyList<PimArea> unread = [];
    private bool firstReadDone;
    private bool choosing;

    /// <summary>Makes the page over a profile's session. Nothing is read until <see cref="RefreshCommand" /> runs.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">Tells the time.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could; none when null.</param>
    public PimPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool>? copy = null)
        : base("pim", AppTexts.PimName.Format())
    {
        this.session = session;
        this.copy = copy ?? (_ => false);
        this.clock = clock;
        endings = new PimEndingWatch(clock, note => Toast(new ToastEventArgs(note, opens: Id)));
        endings.Changed += (_, _) => MarkEndings();
        FilterText = string.Empty;
        ShowAzure = ShowEntra = ShowGroups = true;
        Count();
    }

    /// <summary>Stops the notes about roles ending, for a page being replaced: the profile was switched or the settings read again.</summary>
    public void Dispose() => endings.Dispose();

    // The rail's dot says a role of the person's own is about to end, until it has.
    private void MarkEndings()
    {
        IReadOnlyList<PimEnding> soon = endings.EndingSoon;
        Mark = soon.Count > 0 ? PageMark.Attention : PageMark.None;
        MarkText = soon.Count switch
        {
            0 => string.Empty,
            1 => AppTexts.PimEndingMark.Format(new TextValue("role", soon[0].Role), new TextValue("time", endings.Clock(soon[0].Ends))),
            _ => AppTexts.PimEndingMarkMany.Format(new TextValue("count", soon.Count), new TextValue("time", endings.Clock(soon[^1].Ends))),
        };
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

    /// <summary>What the person typed in the filter box. A role stays when its name, its area or its scope holds the text.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; }

    /// <summary>Which roles are listed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsActiveTab), nameof(CanTick), nameof(TickedActionText))]
    [NotifyCanExecuteChangedFor(nameof(TickAllCommand), nameof(ActOnTickedCommand))]
    public partial PimTab Tab { get; set; }

    /// <summary>Whether the Active tab is chosen, where Permanent only applies.</summary>
    public bool IsActiveTab => Tab == PimTab.Active;

    /// <summary>Whether rows can be ticked: on Eligible and Active, whose rows share one action. Pending's requests are not the person's to act on here.</summary>
    public bool CanTick => Tab != PimTab.Pending;

    /// <summary>How many of the rows shown are ticked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTicked), nameof(SelectionText), nameof(TickedActionText))]
    [NotifyCanExecuteChangedFor(nameof(ActOnTickedCommand), nameof(ClearSelectionCommand), nameof(CopyTickedCommand))]
    public partial int TickedCount { get; private set; }

    /// <summary>Whether a row is ticked, when the selection bar shows.</summary>
    public bool HasTicked => TickedCount > 0;

    /// <summary>How many are ticked, in words.</summary>
    public string SelectionText => AppTexts.PimSelected.FormatCount(TickedCount);

    /// <summary>The selection bar's button: the tab's one action, on every role ticked.</summary>
    public string TickedActionText => (Tab == PimTab.Active ? AppTexts.PimTickedDeactivate : AppTexts.PimTickedActivate).FormatCount(TickedCount);

    /// <summary>The Eligible tab's words and count.</summary>
    [ObservableProperty]
    public partial string EligibleTabText { get; private set; } = string.Empty;

    /// <summary>The Active tab's words and count.</summary>
    [ObservableProperty]
    public partial string ActiveTabText { get; private set; } = string.Empty;

    /// <summary>The Pending tab's words and count.</summary>
    [ObservableProperty]
    public partial string PendingTabText { get; private set; } = string.Empty;

    /// <summary>Which areas the counts leave out because they could not be read, or nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPartlyCounted))]
    public partial string UncountedText { get; private set; } = string.Empty;

    /// <summary>Whether the counts leave an area out.</summary>
    public bool IsPartlyCounted => UncountedText.Length > 0;

    /// <summary>Whether the Azure roles are listed.</summary>
    [ObservableProperty]
    public partial bool ShowAzure { get; set; }

    /// <summary>Whether the Entra roles are listed.</summary>
    [ObservableProperty]
    public partial bool ShowEntra { get; set; }

    /// <summary>Whether the groups are listed.</summary>
    [ObservableProperty]
    public partial bool ShowGroups { get; set; }

    /// <summary>Whether only roles with no end date are listed, on the Active tab.</summary>
    [ObservableProperty]
    public partial bool PermanentOnly { get; set; }

    /// <summary>How many of the tab's rows are shown, when something is filtered out; otherwise nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFiltered))]
    [NotifyCanExecuteChangedFor(nameof(ClearFiltersCommand))]
    public partial string ShownText { get; private set; } = string.Empty;

    /// <summary>Whether anything is filtered out of the tab.</summary>
    public bool IsFiltered => ShownText.Length > 0;

    /// <summary>The row chosen, whose details show beside the table; or none.</summary>
    [ObservableProperty]
    public partial PimRoleRowViewModel? Selected { get; set; }

    /// <summary>The details of the row chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDetails))]
    public partial PimDetailsViewModel? Details { get; private set; }

    /// <summary>Whether a row's details show.</summary>
    public bool HasDetails => Details is not null;

    // Each choice of a row shows its details at once, and reads its settings unless known.
    partial void OnSelectedChanged(PimRoleRowViewModel? value)
    {
        Details = value is null ? null : new PimDetailsViewModel(value, Tab == PimTab.Pending, session, clock, copy, settingsRead);
        if (Details is { ShowsSettings: true } details)
        {
            _ = details.LoadSettingsCommand.ExecuteAsync(null);
        }
    }

    [RelayCommand]
    private void Choose(PimRoleRowViewModel? row) => Selected = row;

    [RelayCommand]
    private void CloseDetails() => Selected = null;

    /// <summary>The activation or deactivation being asked for, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRequest))]
    [NotifyCanExecuteChangedFor(nameof(ActOnTickedCommand))]
    public partial PimRequestViewModel? Request { get; set; }

    /// <summary>Whether a request is open.</summary>
    public bool HasRequest => Request is not null;

    partial void OnFilterTextChanged(string value) => Filter();

    partial void OnPermanentOnlyChanged(bool value) => Filter();

    // Turning the last area off turns the other two on: listing nothing is never the choice.
    partial void OnShowAzureChanged(bool value) => ChangeAreas(value, () => ShowEntra || ShowGroups, () => ShowEntra = ShowGroups = true);

    partial void OnShowEntraChanged(bool value) => ChangeAreas(value, () => ShowAzure || ShowGroups, () => ShowAzure = ShowGroups = true);

    partial void OnShowGroupsChanged(bool value) => ChangeAreas(value, () => ShowAzure || ShowEntra, () => ShowAzure = ShowEntra = true);

    partial void OnTabChanged(PimTab oldValue, PimTab newValue)
    {
        // A tick is for the tab's one action: a role on Eligible and Active must not carry it across.
        Untick(all);
        choices[oldValue] = Choice();
        TabChoice wanted = choices[newValue];
        choosing = true;
        FilterText = wanted.Filter;
        ShowAzure = wanted.Azure;
        ShowEntra = wanted.Entra;
        ShowGroups = wanted.Groups;
        PermanentOnly = wanted.PermanentOnly;
        choosing = false;
        Filter();

        // The panel shows a row of the tab on show: a role on Eligible and Active, a request on Pending.
        Selected = Selected is { } chosen ? InTab(newValue).FirstOrDefault(row => row.Key == chosen.Key) : null;
    }

    [RelayCommand]
    private void ChooseTab(PimTab tab) => Tab = tab;

    [RelayCommand(CanExecute = nameof(IsFiltered))]
    private void ClearFilters()
    {
        choosing = true;
        FilterText = string.Empty;
        ShowAzure = ShowEntra = ShowGroups = true;
        PermanentOnly = false;
        choosing = false;
        Filter();
    }

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("pim refresh");
        IsLoading = true;
        try
        {
            AreaRead[] reads = await Task.WhenAll(Areas.Select(area => session.Pim.ReadAreaAsync(area, cancellationToken)));
            DateTimeOffset now = clock.GetUtcNow();
            HashSet<RoleKey> ticked = [.. all.Where(row => row.IsTicked).Select(row => row.Key)];
            all = [.. reads.SelectMany(read => read.Roles).Select(role => Row(role, now, ticked))];
            endings.Watch(all
                .Where(row => row.State == PimRowState.Active && row.Standing.Active?.Ends is not null)
                .Select(row => new PimEnding(row.Key, row.Role, row.AreaText, row.Standing.Active!.Ends!.Value)));
            settingsRead.Clear();
            unread = [.. Shown.Where(area => reads.Any(read => read.Area == area && read.Warning is not null))];
            firstReadDone = true;
            Count();
            Warnings.Clear();
            foreach (AreaRead read in reads.Where(read => read.Warning is not null))
            {
                string problem = string.Join(' ', new[] { read.Warning!.Text, read.Warning.Hint }.OfType<string>());
                Warnings.Add(AppTexts.PimWarning.Format(new TextValue("area", PimRoleRowViewModel.AreaName(read.Area)), new TextValue("problem", problem)));
            }

            HasWarnings = Warnings.Count > 0;
            Filter();

            // The role chosen stays chosen, as it now stands.
            Selected = Selected is { } chosen ? all.FirstOrDefault(row => row.Key == chosen.Key) : null;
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
            Request = new PimRequestViewModel(row, session, clock, SentAsync, settingsRead);
            _ = Request.ReadLimitsCommand.ExecuteAsync(null);
        }
    }

    [RelayCommand(CanExecute = nameof(CanTick))]
    private void TickAll()
    {
        foreach (PimRoleRowViewModel row in Rows.Where(row => !row.IsFolded))
        {
            row.IsTicked = true;
        }
    }

    [RelayCommand(CanExecute = nameof(HasTicked))]
    private void ClearSelection() => Untick(all);

    // Never over an open request: Ctrl+Enter typed in its reason must not start another.
    private bool CanActOnTicked() => HasTicked && CanTick && Request is null;

    [RelayCommand(CanExecute = nameof(CanActOnTicked))]
    private void ActOnTicked()
    {
        PimAction action = Tab == PimTab.Active ? PimAction.Deactivate : PimAction.Activate;
        Request = new PimRequestViewModel([.. Rows.Where(row => row.IsTicked)], action, session, clock, SentAsync, settingsRead);
        _ = Request.ReadLimitsCommand.ExecuteAsync(null);
    }

    // The ticked rows as the table shows them, with a header row, for a spreadsheet or a ticket.
    [RelayCommand(CanExecute = nameof(HasTicked))]
    private void CopyTicked()
    {
        List<PimRoleRowViewModel> ticked = [.. Rows.Where(row => row.IsTicked)];
        StringBuilder text = new();
        _ = text.AppendJoin('\t', AppTexts.PimColumnRole.Format(), AppTexts.PimColumnScope.Format(), AppTexts.PimColumnState.Format(), AppTexts.PimColumnEnds.Format());
        foreach (PimRoleRowViewModel row in ticked)
        {
            _ = text.AppendLine().AppendJoin('\t', Cell(row.Role), Cell(row.Scope), Cell(row.StateText), Cell(row.EndsText));
        }

        bool copied = copy(text.ToString());
        Toast(new ToastEventArgs(copied ? AppTexts.PimCopiedRows.FormatCount(ticked.Count) : AppTexts.PimCopyRowsFailed.Format(), !copied));
    }

    // Each role sent for gets a note in the corner, so the outcome is seen from any page. The
    // roles sent are unticked; those left out stay ticked for the next go.
    private Task SentAsync()
    {
        if (Request is { } sent)
        {
            IReadOnlySet<RoleKey> leftOut = sent.LeftOut;
            Untick(sent.Rows.Where(row => !leftOut.Contains(row.Key)));
        }

        foreach (PlanLineViewModel line in Request?.Lines.Where(line => line.IsFinished && line.Tone != LineTone.Quiet) ?? [])
        {
            Toast(new ToastEventArgs(AppTexts.PimToast.Format(new TextValue("role", line.Name), new TextValue("result", line.What)), line.Tone == LineTone.Problem));
        }

        return RefreshCommand.ExecuteAsync(null);
    }

    private PimRoleRowViewModel Row(Standing role, DateTimeOffset now, HashSet<RoleKey> ticked)
    {
        PimRoleRowViewModel row = new(role, now) { IsTicked = ticked.Contains(role.Key) };
        row.PropertyChanged += OnRowChanged;
        return row;
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PimRoleRowViewModel.IsTicked))
        {
            CountTicked();
        }
    }

    private void CountTicked() => TickedCount = Rows.Count(row => row.IsTicked);

    private static void Untick(IEnumerable<PimRoleRowViewModel> rows)
    {
        foreach (PimRoleRowViewModel row in rows)
        {
            row.IsTicked = false;
        }
    }

    // A tab or a line break in a cell would split it.
    private static string Cell(string text) => text.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

    [RelayCommand]
    private void CloseRequest()
    {
        if (Request?.CanClose != false)
        {
            Request = null;
        }
    }

    private void ChangeAreas(bool value, Func<bool> othersOn, Action turnOthersOn)
    {
        if (!value && !othersOn())
        {
            turnOthersOn();
        }

        Filter();
    }

    private TabChoice Choice() => new(FilterText, ShowAzure, ShowEntra, ShowGroups, PermanentOnly);

    // An area folded stays folded on every tab and after a refresh, until its heading is clicked again.
    [RelayCommand]
    private void Fold(PimRoleRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        if (!folded.Add(row.Area))
        {
            _ = folded.Remove(row.Area);
        }

        Filter();
    }

    private void Filter()
    {
        if (choosing)
        {
            return;
        }

        string[] words = FilterText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        List<PimRoleRowViewModel> inTab = InTab(Tab);
        List<PimRoleRowViewModel> shown = [.. inTab.Where(row => Listed(row.Area) && (!PermanentOnly || !IsActiveTab || row.Standing.Active?.Permanent == true) && words.All(row.Holds))];
        Rows.Clear();
        foreach (PimRoleRowViewModel row in shown)
        {
            row.IsFolded = folded.Contains(row.Area);
            Rows.Add(row);
        }

        // What is ticked is what is seen: a role filtered out or folded away is unticked, so it is never acted on unseen.
        Untick(all.Except(shown).Concat(shown.Where(row => row.IsFolded)));
        CountTicked();

        TextEntry shownWords = Tab switch
        {
            PimTab.Eligible => AppTexts.PimShownEligible,
            PimTab.Active => AppTexts.PimShownActive,
            PimTab.Pending => AppTexts.PimShownPending,
            _ => throw new InvalidOperationException(Tab.ToString()),
        };
        ShownText = shown.Count == inTab.Count ? string.Empty : shownWords.Format(new TextValue("shown", shown.Count), new TextValue("count", inTab.Count));
    }

    private bool Listed(PimArea area) => area switch
    {
        PimArea.Azure => ShowAzure,
        PimArea.Entra => ShowEntra,
        PimArea.Groups => ShowGroups,
        _ => true,
    };

    // A tab's rows, grouped by area in the order Azure, Entra, Groups. Roles by name then scope, a
    // group's by its name then member before owner, and requests newest first, with no time last.
    private List<PimRoleRowViewModel> InTab(PimTab tab)
    {
        IEnumerable<PimRoleRowViewModel> rows = tab switch
        {
            PimTab.Eligible => all.Where(row => row.Standing.Eligible is not null),
            PimTab.Active => all.Where(row => row.Standing.Active is not null),
            PimTab.Pending => all.Where(row => row.Standing.Waiting is not null),
            _ => throw new InvalidOperationException(tab.ToString()),
        };
        IOrderedEnumerable<PimRoleRowViewModel> grouped = rows.OrderBy(row => Array.IndexOf(Shown, row.Area));
        return tab == PimTab.Pending
            ? [.. grouped.ThenBy(row => row.Standing.Waiting!.Created is null).ThenByDescending(row => row.Standing.Waiting!.Created)]
            : [.. grouped.ThenBy(row => row.Area == PimArea.Groups ? row.Scope : row.Role, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Area == PimArea.Groups ? row.Standing.Role : row.Scope, StringComparer.OrdinalIgnoreCase)];
    }

    // Two dots while the first read is under way, a dash when no area could be read, and otherwise
    // the count of what could be, saying which areas it leaves out.
    private void Count()
    {
        string Of(PimTab tab) => !firstReadDone ? ".." : unread.Count == Shown.Length ? "-" : InTab(tab).Count.ToString(CultureInfo.InvariantCulture);
        EligibleTabText = AppTexts.PimTabEligible.Format(new TextValue("count", Of(PimTab.Eligible)));
        ActiveTabText = AppTexts.PimTabActive.Format(new TextValue("count", Of(PimTab.Active)));
        PendingTabText = AppTexts.PimTabPending.Format(new TextValue("count", Of(PimTab.Pending)));
        string[] names = [.. unread.Select(PimRoleRowViewModel.AreaName)];
        UncountedText = names.Length switch
        {
            0 => string.Empty,
            1 => AppTexts.PimTabUncounted.Format(new TextValue("areas", names[0])),
            _ => AppTexts.PimTabUncounted.Format(new TextValue("areas", AppTexts.PimAreasTwo.Format(new TextValue("first", names[0]), new TextValue("second", names[1])))),
        };
    }

    private sealed record TabChoice(string Filter = "", bool Azure = true, bool Entra = true, bool Groups = true, bool PermanentOnly = false);
}
