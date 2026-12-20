using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The form that adds a schedule, or changes one in its place in the list: the runbook, picked
/// from the person's runbooks, the time, the days as chips Monday to Sunday, and what will happen,
/// in a sentence. Nothing is kept until Add or Save.
/// </summary>
public sealed partial class ScheduleEditorViewModel : ObservableObject
{
    private readonly ScheduleWatch watch;
    private readonly Func<Schedule?> was;
    private readonly Action<ScheduleEditorViewModel> save;
    private readonly Action cancel;
    private IReadOnlyList<RunbookPageViewModel> pages;

    /// <summary>Makes the form, filled in with the schedule being changed, or for a new one: no runbook, 08:00, Monday to Friday.</summary>
    /// <param name="watch">The schedules, which say when the one in the form would next run.</param>
    /// <param name="pages">The runbook pages there are now, the team's and the person's own.</param>
    /// <param name="was">The schedule being changed, as it stands now; null for a new one.</param>
    /// <param name="save">Adds or keeps what the form holds, and closes it.</param>
    /// <param name="cancel">Closes it, keeping nothing.</param>
    public ScheduleEditorViewModel(ScheduleWatch watch, IReadOnlyList<RunbookPageViewModel> pages, Func<Schedule?> was, Action<ScheduleEditorViewModel> save, Action cancel)
    {
        this.watch = watch ?? throw new ArgumentNullException(nameof(watch));
        this.pages = pages ?? throw new ArgumentNullException(nameof(pages));
        this.was = was ?? throw new ArgumentNullException(nameof(was));
        this.save = save ?? throw new ArgumentNullException(nameof(save));
        this.cancel = cancel ?? throw new ArgumentNullException(nameof(cancel));
        Schedule? changing = was();
        IsNew = changing is null;
        Runbook = changing?.Runbook;
        AtText = (changing?.At ?? Schedule.DefaultAt).ToString("HH:mm", CultureInfo.InvariantCulture);
        ScheduleDays days = changing?.Days ?? ScheduleDays.Weekdays;
        Days = [.. ScheduleWords.Week.Select(day => new ScheduleDayViewModel(day, (days & day) != ScheduleDays.None))];
        Runbooks = Chips();
    }

    /// <summary>Whether it adds a schedule, rather than changing one.</summary>
    public bool IsNew { get; }

    /// <summary>The form's heading.</summary>
    public string Heading => (IsNew ? AppTexts.SchedulesAdding : AppTexts.SchedulesEditing).Format();

    /// <summary>The words on the button that adds or keeps it.</summary>
    public string SaveText => (IsNew ? AppTexts.SchedulesFormAdd : AppTexts.SchedulesFormSave).Format();

    /// <summary>A chip for each runbook, and one for the runbook chosen when it has gone, named by its id.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<BuilderChoice> Runbooks { get; private set; }

    /// <summary>The id of the runbook chosen; null until one is.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Explained))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string? Runbook { get; private set; }

    /// <summary>The time typed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TimeProblem), nameof(HasTimeProblem), nameof(Explained))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string AtText { get; set; }

    /// <summary>The time typed, or null when it is not one.</summary>
    public TimeOnly? At => Schedule.TimeOf(AtText);

    /// <summary>A chip for each day of the week, Monday first.</summary>
    public IReadOnlyList<ScheduleDayViewModel> Days { get; }

    /// <summary>The days chosen.</summary>
    public ScheduleDays ChosenDays => Days.Where(day => day.IsOn).Aggregate(ScheduleDays.None, (all, day) => all | day.Day);

    /// <summary>What is wrong with the time typed, or empty.</summary>
    public string TimeProblem => At is null ? AppTexts.SchedulesAtBad.Format() : string.Empty;

    /// <summary>Whether the time typed is not one.</summary>
    public bool HasTimeProblem => TimeProblem.Length > 0;

    /// <summary>What is wrong with the days, or empty: no day chosen.</summary>
    public string DaysProblem => ChosenDays == ScheduleDays.None ? AppTexts.SchedulesDaysNone.Format() : string.Empty;

    /// <summary>Whether no day is chosen.</summary>
    public bool HasDaysProblem => DaysProblem.Length > 0;

    /// <summary>What the schedule in the form would do, in a sentence; empty while its time or days say what is wrong.</summary>
    public string Explained
    {
        get
        {
            if (Runbook is not { } id)
            {
                return AppTexts.SchedulesExplainNone.Format();
            }

            if (pages.FirstOrDefault(page => page.Id == RunbookPageViewModel.IdFor(id)) is not { } chosen)
            {
                return AppTexts.SchedulesExplainGone.Format();
            }

            if (At is not { } at || ChosenDays == ScheduleDays.None)
            {
                return string.Empty;
            }

            TextValue name = new("name", chosen.Title);
            TextValue next = new("next", ScheduleWords.Next(watch.Made(id, at, ChosenDays, was()), watch.Today));
            return chosen.WaitsForPerson is { } why
                ? AppTexts.SchedulesExplainOffered.Format(name, new TextValue("why", why), next)
                : AppTexts.SchedulesExplainRuns.Format(name, next);
        }
    }

    /// <summary>Offers the runbooks there are now, keeping the one chosen: they change as the person saves their own.</summary>
    /// <param name="now">The runbook pages there are now.</param>
    public void Offer(IReadOnlyList<RunbookPageViewModel> now)
    {
        pages = now ?? throw new ArgumentNullException(nameof(now));
        Runbooks = Chips();
        OnPropertyChanged(nameof(Explained));
    }

    /// <summary>What a screen reader says for it.</summary>
    /// <returns>Its heading.</returns>
    public override string ToString() => Heading;

    // A runbook's id, from its page's: the page's id is the runbook's after the runbook pages' own start.
    private static string RunbookOf(RunbookPageViewModel page) => page.Id[RunbookPageViewModel.IdFor(string.Empty).Length..];

    [RelayCommand]
    private void ChooseRunbook(BuilderChoice? choice)
    {
        if (choice is null)
        {
            return;
        }

        Runbook = choice.Value;
        foreach (BuilderChoice chip in Runbooks)
        {
            chip.Mark(chip.Value == Runbook);
        }
    }

    [RelayCommand]
    private void ToggleDay(ScheduleDayViewModel? day)
    {
        if (day is null)
        {
            return;
        }

        day.IsOn = !day.IsOn;
        OnPropertyChanged(nameof(ChosenDays));
        OnPropertyChanged(nameof(DaysProblem));
        OnPropertyChanged(nameof(HasDaysProblem));
        OnPropertyChanged(nameof(Explained));
        SaveCommand.NotifyCanExecuteChanged();
    }

    private bool CanSave() => Runbook is not null && At is not null && ChosenDays != ScheduleDays.None;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        if (CanSave())
        {
            save(this);
        }
    }

    [RelayCommand]
    private void Cancel() => cancel();

    private List<BuilderChoice> Chips()
    {
        List<BuilderChoice> chips = [.. pages.Select(page => new BuilderChoice(RunbookOf(page), page.Title))];
        if (Runbook is { } chosen && chips.TrueForAll(chip => chip.Value != chosen))
        {
            chips.Add(new BuilderChoice(chosen, chosen));
        }

        foreach (BuilderChoice chip in chips)
        {
            chip.Mark(chip.Value == Runbook);
        }

        return chips;
    }
}
