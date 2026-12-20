using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// The columns of earlier steps' tables that a pivot or a device check is given, chosen as a hunt
/// chooses its own: a step before it that lists rows, one of its columns (typed for a hunt, whose
/// columns are its query's), and a name for the values, which the step's facts say as it runs.
/// The limits and checks are a hunt's: five columns at most, each name a KQL name used once, and
/// none the name of what the runbook asks for at Run.
/// </summary>
public sealed partial class StepUsesViewModel : ObservableObject
{
    // The most columns a step is given, as the settings file allows.
    private const int MostUses = 5;

    // The longest a column's name may be, as the settings file allows.
    private const int LongestColumn = 128;

    private IReadOnlyList<(string Id, int Number, string Title, string Kind)> earlier = [];

    /// <summary>Makes the row.</summary>
    /// <param name="uses">The columns as written; none when null.</param>
    /// <param name="tip">What the row does, said on its label.</param>
    public StepUsesViewModel(IReadOnlyList<HuntUse>? uses, string tip)
    {
        Tip = tip;
        Uses = [.. (uses ?? []).Select(use => new HuntUseViewModel(use))];
        UseColumnTyped = string.Empty;
        UseName = string.Empty;
        UseSteps = UseStepsRow();
        StepChosen();
    }

    /// <summary>Raised when a column is added or removed.</summary>
    public event EventHandler? Changed;

    /// <summary>What the row does, said on its label.</summary>
    public string Tip { get; }

    /// <summary>The columns it is given.</summary>
    public ObservableCollection<HuntUseViewModel> Uses { get; }

    /// <summary>The columns as the settings file writes them; null for none.</summary>
    public IReadOnlyList<HuntUse>? Value => Uses.Count > 0 ? [.. Uses.Select(use => use.Use)] : null;

    /// <summary>The names of what the runbook asks for at Run, which no column's name may take: the builder page sets them.</summary>
    public IReadOnlyList<string> Asked { get; private set; } = [];

    /// <summary>Whether a column comes from a step that is no longer before it.</summary>
    public bool Strays => Uses.Any(use => earlier.All(step => step.Id != use.Use.Step));

    /// <summary>Whether the row shows: once a step before it lists rows, or it is given a column already.</summary>
    public bool ShowsUses => Uses.Count > 0 || CanChooseUse;

    /// <summary>Whether there is a step before it to give it a column of: one that lists rows.</summary>
    public bool CanChooseUse => earlier.Any(step => BuilderStepViewModel.FindsRowsOf(step.Kind));

    /// <summary>The chips for the step to give it a column of: each step before it that lists rows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UseColumns), nameof(TypesColumn))]
    public partial ChoiceRow UseSteps { get; private set; }

    /// <summary>The chips for the column, when the step chosen is a check, whose columns are known; null for a hunt.</summary>
    public ChoiceRow? UseColumns { get; private set; }

    /// <summary>Whether the column is typed: the step chosen is a hunt, whose columns are its query's.</summary>
    public bool TypesColumn => UseSteps.Value.Length > 0 && UseColumns is null;

    /// <summary>The column typed, for a hunt.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddUseCommand))]
    [NotifyPropertyChangedFor(nameof(UseProblem), nameof(HasUseProblem))]
    public partial string UseColumnTyped { get; set; }

    /// <summary>The name the step's facts give the values.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddUseCommand))]
    [NotifyPropertyChangedFor(nameof(UseProblem), nameof(HasUseProblem))]
    public partial string UseName { get; set; }

    /// <summary>Why the column can't be added as it stands, said under Add while it is disabled; empty when it can, or nothing is typed yet.</summary>
    public string UseProblem =>
        Uses.Count >= MostUses ? AppTexts.BuilderUseFullStep.Format(new TextValue("count", MostUses))
        : UseSteps.Value.Length == 0 || UseColumn.Length == 0 || UseName.Trim().Length == 0 ? string.Empty
        : UseColumn.Length > LongestColumn ? AppTexts.BuilderUseColumnLong.Format(new TextValue("count", LongestColumn))
        : !HuntInput.IsName(UseName.Trim()) ? AppTexts.BuilderNameShape.Format()
        : Taken(UseName.Trim()) ? AppTexts.BuilderNameTaken.Format(new TextValue("name", UseName.Trim()))
        : string.Empty;

    /// <summary>Whether there is a reason to show under Add.</summary>
    public bool HasUseProblem => UseProblem.Length > 0;

    // The column chosen or typed.
    private string UseColumn => UseColumns?.Value ?? UseColumnTyped.Trim();

    /// <summary>Tells it what its runbook asks for at Run, whose names its columns may not take.</summary>
    /// <param name="names">Their names, in order.</param>
    public void Ask(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        if (!names.SequenceEqual(Asked, StringComparer.Ordinal))
        {
            Asked = [.. names];
            CanAddChanged();
        }
    }

    /// <summary>Tells it the steps before its step, whose columns it offers, as its step was told them.</summary>
    /// <param name="steps">The steps before it but the sign-in: id, number, name and kind.</param>
    public void Offer(IReadOnlyList<(string Id, int Number, string Title, string Kind)> steps)
    {
        earlier = steps ?? throw new ArgumentNullException(nameof(steps));
        string before = UseSteps.Value;
        UseSteps = UseStepsRow();
        if (UseSteps.Value != before)
        {
            StepChosen();
        }

        foreach (HuntUseViewModel use in Uses)
        {
            use.ShowStep(earlier.FirstOrDefault(step => step.Id == use.Use.Step) is { Id: not null } from ? Chip(from.Number, from.Title) : use.Use.Step);
        }

        OnPropertyChanged(nameof(ShowsUses));
        OnPropertyChanged(nameof(CanChooseUse));
    }

    // A chip's words for a step before it, by its number and name, as the step's own chips say it.
    private static string Chip(int number, string title) => AppTexts.BuilderOnlyIfStep.Format(new TextValue("number", number), new TextValue("step", title));

    // Whether a name is a column's already, or an input's.
    private bool Taken(string name) => Uses.Any(use => use.Use.Name == name) || Asked.Contains(name, StringComparer.Ordinal);

    // The steps before it that list rows, the latest chosen: the one most likely wanted.
    private ChoiceRow UseStepsRow()
    {
        List<BuilderChoice> steps = [.. earlier.Where(step => BuilderStepViewModel.FindsRowsOf(step.Kind)).Select(step => new BuilderChoice(step.Id, Chip(step.Number, step.Title)))];
        string chosen = UseSteps is { } row && steps.Any(step => step.Value == row.Value) ? row.Value : steps.LastOrDefault()?.Value ?? string.Empty;
        ChoiceRow chips = new(steps, chosen, AppTexts.BuilderUses.Format());
        chips.Changed += (_, _) => StepChosen();
        return chips;
    }

    private void StepChosen()
    {
        UseColumns = Columns(UseSteps.Value);
        OnPropertyChanged(nameof(UseColumns));
        OnPropertyChanged(nameof(TypesColumn));
        Default();
    }

    // The chips of a check's columns, the first chosen; null for a hunt, or no step.
    private ChoiceRow? Columns(string step)
    {
        if (earlier.FirstOrDefault(each => each.Id == step) is not { Id: not null } chosen || RunbookSettings.ColumnsOf(chosen.Kind) is not { } columns)
        {
            return null;
        }

        ChoiceRow row = new(columns.Select(column => new BuilderChoice(column, column)), columns[0], AppTexts.BuilderUseColumn.Format());
        row.Changed += (_, _) => Default();
        return row;
    }

    // The name as the step and column chosen make it, such as alerts_Device, to change if wanted.
    private void Default()
    {
        string joined = new([.. $"{UseSteps.Value}_{UseColumn}".Select(letter => char.IsAsciiLetterOrDigit(letter) ? letter : '_')]);
        UseName = joined.Length > 0 && char.IsAsciiDigit(joined[0]) ? "_" + joined : joined;
        CanAddChanged();
    }

    private bool CanAddUse() =>
        UseSteps.Value.Length > 0 && UseColumn.Length > 0 && UseColumn.Length <= LongestColumn && Uses.Count < MostUses
        && HuntInput.IsName(UseName.Trim()) && !Taken(UseName.Trim());

    // Whether Add can be pressed changed, and so may the reason it can't.
    private void CanAddChanged()
    {
        AddUseCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(UseProblem));
        OnPropertyChanged(nameof(HasUseProblem));
    }

    [RelayCommand(CanExecute = nameof(CanAddUse))]
    private void AddUse()
    {
        HuntUseViewModel use = new(new HuntUse(UseSteps.Value, UseColumn, UseName.Trim()));
        use.ShowStep(UseSteps.Choices.Single(choice => choice.IsChosen).Text);
        Uses.Add(use);
        Used();
    }

    [RelayCommand]
    private void RemoveUse(HuntUseViewModel? use)
    {
        if (use is not null && Uses.Remove(use))
        {
            Used();
        }
    }

    // What it is given changed: its step is told.
    private void Used()
    {
        OnPropertyChanged(nameof(ShowsUses));
        CanAddChanged();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Typed before the chips are made, as the row is first set up, there is nothing to name yet.
    partial void OnUseColumnTypedChanged(string value)
    {
        if (UseSteps is not null)
        {
            Default();
        }
    }
}
