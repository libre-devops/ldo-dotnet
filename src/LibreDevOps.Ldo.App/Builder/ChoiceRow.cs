using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>One chip in a row of them.</summary>
/// <param name="value">What it stands for, as the settings file writes it.</param>
/// <param name="text">What it says.</param>
public sealed class BuilderChoice(string value, string text) : ObservableObject
{
    private bool chosen;

    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>What it stands for.</summary>
    public string Value { get; } = value;

    /// <summary>What it says.</summary>
    public string Text { get; } = text;

    /// <summary>
    /// What a screen reader says for it: its row's label, then its own words, so that Any under
    /// Minimum severity is not the Any under Expected result. Its own words when its row has no label.
    /// </summary>
    public string Spoken { get; internal set; } = text;

    /// <summary>Its row, which is told when its chip is pressed.</summary>
    internal ChoiceRow? Row { get; set; }

    /// <summary>
    /// Whether it is the one chosen. Setting it chooses it in its row, as a chip pressed does;
    /// clearing it does nothing, as a row always has one chosen.
    /// </summary>
    public bool IsChosen
    {
        get => chosen;
        set
        {
            if (value && !chosen)
            {
                Row?.ChooseCommand.Execute(this);
            }
        }
    }

    /// <summary>Marks it chosen or not, as its row says.</summary>
    /// <param name="now">Whether it is the one chosen.</param>
    internal void Mark(bool now)
    {
        if (chosen != now)
        {
            chosen = now;
            OnPropertyChanged(nameof(IsChosen));
        }
    }
}

/// <summary>A row of chips, one chosen: a step's window, area or what it expects.</summary>
public sealed partial class ChoiceRow : ObservableObject
{
    private readonly List<BuilderChoice> choices;

    /// <summary>Makes the row.</summary>
    /// <param name="offered">The chips.</param>
    /// <param name="chosen">The value chosen: one not offered (written by hand in a team's file) gets a chip of its own.</param>
    /// <param name="label">What the row sets, as its label says, for a screen reader to say before each chip; null for none.</param>
    /// <param name="other">The words for a value not offered, such as "200 hours" for 200; the value itself when not given.</param>
    public ChoiceRow(IEnumerable<BuilderChoice> offered, string chosen, string? label = null, Func<string, string>? other = null)
    {
        choices = [.. offered];
        if (choices.TrueForAll(choice => choice.Value != chosen))
        {
            choices.Add(new BuilderChoice(chosen, other?.Invoke(chosen) ?? chosen));
        }

        foreach (BuilderChoice choice in choices)
        {
            choice.Row = this;
            if (label is { Length: > 0 })
            {
                choice.Spoken = AppTexts.SpokenFact.Format(new TextValue("label", label), new TextValue("value", choice.Text));
            }
        }

        Value = chosen;
        Mark();
    }

    /// <summary>Raised when another is chosen.</summary>
    public event EventHandler? Changed;

    /// <summary>The chips.</summary>
    public IReadOnlyList<BuilderChoice> Choices => choices;

    /// <summary>The value chosen.</summary>
    [ObservableProperty]
    public partial string Value { get; private set; }

    [RelayCommand]
    private void Choose(BuilderChoice? choice)
    {
        if (choice is null || choice.Value == Value)
        {
            return;
        }

        Value = choice.Value;
        Mark();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Mark()
    {
        foreach (BuilderChoice choice in choices)
        {
            choice.Mark(choice.Value == Value);
        }
    }
}
