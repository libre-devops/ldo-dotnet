using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// A schedule's line in the Settings page's list: its time, its runbook, its days, and what will
/// happen next, or that its runbook has gone. While it is being changed, its form shows in its place.
/// </summary>
public sealed partial class ScheduleRowViewModel : ObservableObject
{
    /// <summary>Makes the line.</summary>
    /// <param name="schedule">The schedule.</param>
    /// <param name="page">Its runbook's page; null when the runbook has gone.</param>
    /// <param name="today">The day it is, in this computer's time.</param>
    public ScheduleRowViewModel(Schedule schedule, RunbookPageViewModel? page, DateOnly today) => Show(schedule, page, today);

    /// <summary>The schedule.</summary>
    public Schedule Schedule { get; private set; }

    /// <summary>The runbook's name, or its id when it has gone.</summary>
    public string Name { get; private set; }

    /// <summary>The time, such as 08:00.</summary>
    public string AtText => Schedule.AtText;

    /// <summary>The days, such as Mon to Fri.</summary>
    public string DaysText => ScheduleWords.Days(Schedule.Days);

    /// <summary>Whether the runbook has gone: the schedule then never runs.</summary>
    public bool IsGone { get; private set; }

    /// <summary>What will happen and when, or that the runbook has gone and what to do.</summary>
    public string Said { get; private set; }

    /// <summary>What a screen reader says for its Edit button.</summary>
    public string EditSpoken => AppTexts.SchedulesEditSpoken.Format(Spoken());

    /// <summary>What a screen reader says for its Remove button.</summary>
    public string RemoveSpoken => AppTexts.SchedulesRemoveSpoken.Format(Spoken());

    /// <summary>The form changing it, shown in its place; null when it is not being changed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing), nameof(IsShowing))]
    public partial ScheduleEditorViewModel? Editor { get; internal set; }

    /// <summary>Whether its form is open.</summary>
    public bool IsEditing => Editor is not null;

    /// <summary>Whether the line itself shows, rather than its form.</summary>
    public bool IsShowing => Editor is null;

    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its runbook, time and days.</returns>
    public override string ToString() => AppTexts.SchedulesRowSpoken.Format(Spoken());

    /// <summary>Shows a schedule as it stands now: the list's lines are kept, and each shows the schedule in its place.</summary>
    /// <param name="schedule">The schedule.</param>
    /// <param name="page">Its runbook's page; null when the runbook has gone.</param>
    /// <param name="today">The day it is, in this computer's time.</param>
    [MemberNotNull(nameof(Schedule), nameof(Name), nameof(Said))]
    internal void Show(Schedule schedule, RunbookPageViewModel? page, DateOnly today)
    {
        Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
        Name = page?.Title ?? schedule.Runbook;
        IsGone = page is null;
        TextValue next = new("next", ScheduleWords.Next(schedule, today));
        Said = page is null
            ? AppTexts.SchedulesGone.Format()
            : page.WaitsForPerson is { } why
                ? AppTexts.SchedulesOffered.Format(new TextValue("why", why), next)
                : AppTexts.SchedulesRuns.Format(next);

        // Every part of the line may have changed.
        OnPropertyChanged(string.Empty);
    }

    private TextValue[] Spoken() => [new("name", Name), new("at", AtText), new("days", DaysText)];
}
