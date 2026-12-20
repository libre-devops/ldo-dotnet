using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The Settings page's part for scheduled runbooks: a line for each schedule, in the order of
/// their times, with Edit and Remove; Add schedule, whose form asks for the runbook, the time and
/// the days; and which time zone they are in. One form is open at a time, and Edit opens it in
/// the schedule's place. What a form holds is kept when it is added or saved, the rest at once.
/// </summary>
public sealed partial class SchedulesViewModel : ObservableObject
{
    private readonly ScheduleWatch watch;
    private readonly Func<IReadOnlyList<RunbookPageViewModel>> runbooks;

    /// <summary>Makes the part.</summary>
    /// <param name="watch">The watch that keeps and runs the schedules.</param>
    /// <param name="runbooks">The runbook pages there are now, the team's and the person's own.</param>
    public SchedulesViewModel(ScheduleWatch watch, Func<IReadOnlyList<RunbookPageViewModel>> runbooks)
    {
        this.watch = watch ?? throw new ArgumentNullException(nameof(watch));
        this.runbooks = runbooks ?? throw new ArgumentNullException(nameof(runbooks));

        // A schedule done for the day says when it runs next.
        watch.Changed += (_, _) => Show();
        Show();
    }

    /// <summary>A line for each schedule, in the order of their times.</summary>
    public ObservableCollection<ScheduleRowViewModel> Rows { get; } = [];

    /// <summary>The form for a new schedule, below the list; null when it is closed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAdding), nameof(ShowsAdd), nameof(HasNone))]
    public partial ScheduleEditorViewModel? Adding { get; private set; }

    /// <summary>Whether the form for a new schedule is open.</summary>
    public bool IsAdding => Adding is not null;

    /// <summary>Whether Add schedule shows: not while its form is open in its place.</summary>
    public bool ShowsAdd => Adding is null;

    /// <summary>Whether there is a schedule: the list is drawn only then, so an empty list is never read out.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>Whether there is no schedule, and none being added.</summary>
    public bool HasNone => Rows.Count == 0 && Adding is null;

    /// <summary>Whether a form is open, adding a schedule or changing one.</summary>
    public bool IsEditing => Adding is not null || Rows.Any(row => row.IsEditing);

    /// <summary>Which time zone the schedules are in, naming this computer's.</summary>
    public string ZoneText => AppTexts.SchedulesZone.Format(new TextValue("zone", watch.Zone.DisplayName));

    /// <summary>Shows the runbooks there are now, as the Settings page is shown: they change as the person saves, renames or deletes their own.</summary>
    public void Refresh()
    {
        Show();
        IReadOnlyList<RunbookPageViewModel> now = runbooks();
        Adding?.Offer(now);
        foreach (ScheduleRowViewModel row in Rows)
        {
            row.Editor?.Offer(now);
        }
    }

    private bool CanOpen() => !IsEditing;

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Add()
    {
        if (IsEditing)
        {
            return;
        }

        Adding = new ScheduleEditorViewModel(watch, runbooks(), () => null, Keep, Close);
        Opened();
    }

    // The form opens in the line's place, filled in with the schedule as it stands.
    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Edit(ScheduleRowViewModel? row)
    {
        int index = row is null ? -1 : Rows.IndexOf(row);
        if (row is null || index < 0 || IsEditing)
        {
            return;
        }

        row.Editor = new ScheduleEditorViewModel(watch, runbooks(), () => index < watch.Schedules.Count ? watch.Schedules[index] : null, Keep, Close);
        Opened();
    }

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Remove(ScheduleRowViewModel? row)
    {
        int index = row is null ? -1 : Rows.IndexOf(row);
        if (index >= 0 && !IsEditing)
        {
            watch.Remove(index);
        }
    }

    // Adds what the form holds, or keeps the schedule it changes, then closes it.
    private void Keep(ScheduleEditorViewModel form)
    {
        if (form.Runbook is not { } runbook || form.At is not { } at || form.ChosenDays == ScheduleDays.None)
        {
            return;
        }

        if (Rows.FirstOrDefault(row => row.Editor == form) is { } changing)
        {
            watch.Change(Rows.IndexOf(changing), runbook, at, form.ChosenDays);
        }
        else
        {
            watch.Add(runbook, at, form.ChosenDays);
        }

        Close();
    }

    private void Close()
    {
        Adding = null;
        foreach (ScheduleRowViewModel row in Rows)
        {
            row.Editor = null;
        }

        Opened();
    }

    // Only one form is open at a time: Add, Edit and Remove wait for it to close.
    private void Opened()
    {
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(HasNone));
        AddCommand.NotifyCanExecuteChanged();
        EditCommand.NotifyCanExecuteChanged();
        RemoveCommand.NotifyCanExecuteChanged();
    }

    // Each line shows the schedule in its place, so the line being changed keeps its form.
    private void Show()
    {
        IReadOnlyList<RunbookPageViewModel> now = runbooks();
        IReadOnlyList<Schedule> schedules = watch.Schedules;
        DateOnly today = watch.Today;
        while (Rows.Count > schedules.Count)
        {
            Rows.RemoveAt(Rows.Count - 1);
        }

        for (int at = 0; at < schedules.Count; at++)
        {
            Schedule schedule = schedules[at];
            RunbookPageViewModel? page = now.FirstOrDefault(each => each.Id == RunbookPageViewModel.IdFor(schedule.Runbook));
            if (at < Rows.Count)
            {
                Rows[at].Show(schedule, page, today);
            }
            else
            {
                Rows.Add(new ScheduleRowViewModel(schedule, page, today));
            }
        }

        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(HasNone));
    }
}
