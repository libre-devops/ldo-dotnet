using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The Settings page's part for the shift start: a chip for each runbook, or Off, the time it is
/// due from, and what will happen, in a sentence. A choice is kept as it is made.
/// </summary>
public sealed partial class ShiftStartViewModel : ObservableObject
{
    /// <summary>The chip's value for no runbook.</summary>
    public const string OffValue = "";

    private readonly ShiftStartWatch watch;
    private readonly Func<IReadOnlyList<RunbookPageViewModel>> runbooks;

    /// <summary>Makes the part.</summary>
    /// <param name="watch">The watch it sets.</param>
    /// <param name="runbooks">The runbook pages there are now, the team's and the person's own.</param>
    public ShiftStartViewModel(ShiftStartWatch watch, Func<IReadOnlyList<RunbookPageViewModel>> runbooks)
    {
        this.watch = watch ?? throw new ArgumentNullException(nameof(watch));
        this.runbooks = runbooks ?? throw new ArgumentNullException(nameof(runbooks));
        Runbooks = Row();
        AtText = watch.Current.AtText;
    }

    /// <summary>The chips: Off, then each runbook.</summary>
    [ObservableProperty]
    public partial ChoiceRow Runbooks { get; private set; }

    /// <summary>The time typed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(HasProblem))]
    public partial string AtText { get; set; }

    /// <summary>What is wrong with the time typed, or empty.</summary>
    public string Problem => ShiftStart.TimeOf(AtText) is null ? AppTexts.ShiftAtBad.Format() : string.Empty;

    /// <summary>Whether the time typed is not one.</summary>
    public bool HasProblem => Problem.Length > 0;

    /// <summary>What will happen, in a sentence.</summary>
    public string Explained
    {
        get
        {
            ShiftStart shift = watch.Current;
            if (shift.Page is not { } id)
            {
                return AppTexts.ShiftExplainOff.Format();
            }

            if (runbooks().FirstOrDefault(page => page.Id == id) is not { } chosen)
            {
                return AppTexts.ShiftExplainGone.Format();
            }

            TextValue at = new("at", shift.AtText);
            TextValue name = new("name", chosen.Title);
            TextValue next = new("next", (shift.Done == watch.Today ? AppTexts.ShiftNextTomorrow : AppTexts.ShiftNextToday).Format(at));
            return chosen.WaitsForPerson is { } why
                ? AppTexts.ShiftExplainOffered.Format(name, new TextValue("why", why), at, next)
                : AppTexts.ShiftExplainRuns.Format(name, at, next);
        }
    }

    /// <summary>Offers the runbooks there are now, as the Settings page is shown: they change as the person saves their own.</summary>
    public void Refresh()
    {
        Runbooks = Row();
        OnPropertyChanged(nameof(Explained));
    }

    private ChoiceRow Row()
    {
        ChoiceRow row = new(
            [new BuilderChoice(OffValue, AppTexts.ShiftOff.Format()), .. runbooks().Select(page => new BuilderChoice(page.Id, page.Title))],
            watch.Current.Page ?? OffValue);
        row.Changed += (_, _) => Apply();
        return row;
    }

    private void Apply()
    {
        if (ShiftStart.TimeOf(AtText) is { } at)
        {
            watch.Set(Runbooks.Value.Length == 0 ? null : Runbooks.Value, at);
        }

        OnPropertyChanged(nameof(Explained));
    }

    partial void OnAtTextChanged(string value) => Apply();
}
