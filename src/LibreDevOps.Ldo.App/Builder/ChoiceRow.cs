using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>One chip in a row of them.</summary>
/// <param name="value">What it stands for, as the settings file writes it.</param>
/// <param name="text">What it says.</param>
public sealed partial class BuilderChoice(string value, string text) : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>What it stands for.</summary>
    public string Value { get; } = value;

    /// <summary>What it says.</summary>
    public string Text { get; } = text;

    /// <summary>Whether it is the one chosen.</summary>
    [ObservableProperty]
    public partial bool IsChosen { get; set; }
}

/// <summary>A row of chips, one chosen: a step's window, area or what it expects.</summary>
public sealed partial class ChoiceRow : ObservableObject
{
    private readonly List<BuilderChoice> choices;

    /// <summary>Makes the row.</summary>
    /// <param name="offered">The chips.</param>
    /// <param name="chosen">The value chosen: one not offered (written by hand in a team's file) gets a chip of its own.</param>
    public ChoiceRow(IEnumerable<BuilderChoice> offered, string chosen)
    {
        choices = [.. offered];
        if (choices.TrueForAll(choice => choice.Value != chosen))
        {
            choices.Add(new BuilderChoice(chosen, chosen));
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
            choice.IsChosen = choice.Value == Value;
        }
    }
}
