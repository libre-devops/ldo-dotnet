using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// One duration a PIM step can ask for, as its chip shows it once the role's policy is read:
/// Maximum says how long that is, and a duration the policy doesn't allow can't be chosen, its
/// tooltip saying why. Choosing it chooses the duration it stands for in the step's row.
/// </summary>
public sealed class DurationChip : ObservableObject
{
    private readonly BuilderChoice choice;

    /// <summary>Makes the chip for one of the row's durations.</summary>
    /// <param name="choice">The duration, in the step's row.</param>
    public DurationChip(BuilderChoice choice)
    {
        this.choice = choice ?? throw new ArgumentNullException(nameof(choice));
        Text = choice.Text;
        Spoken = choice.Spoken;
        choice.PropertyChanged += OnChoiceChanged;
    }

    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>The duration, as the settings file writes it; empty for the maximum.</summary>
    public string Value => choice.Value;

    /// <summary>What it says, such as "Maximum (4 hours)".</summary>
    public string Text { get; private set; }

    /// <summary>What a screen reader says for it: its row's label, then its own words.</summary>
    public string Spoken { get; private set; }

    /// <summary>Why it can't be chosen, as its tooltip says; empty when it can.</summary>
    public string Refusal { get; private set; } = string.Empty;

    /// <summary>What its duration's chip says before the policy is known, such as "Maximum".</summary>
    internal string Plain => choice.Text;

    /// <summary>Whether it can be chosen: the policy allows it, or isn't known.</summary>
    public bool CanChoose => Refusal.Length == 0;

    /// <summary>Its tooltip: why it can't be chosen, or null for none.</summary>
    public string? Tip => CanChoose ? null : Refusal;

    /// <summary>Whether it is the one chosen. Setting it chooses it, unless it can't be chosen.</summary>
    public bool IsChosen
    {
        get => choice.IsChosen;
        set
        {
            if (value && CanChoose)
            {
                choice.IsChosen = true;
            }
        }
    }

    /// <summary>Shows it as the role's policy has it.</summary>
    /// <param name="text">What it says.</param>
    /// <param name="spoken">What a screen reader says for it.</param>
    /// <param name="refusal">Why it can't be chosen; empty when it can.</param>
    internal void Show(string text, string spoken, string refusal)
    {
        if (string.Equals(Text, text, StringComparison.Ordinal) && string.Equals(Spoken, spoken, StringComparison.Ordinal) && string.Equals(Refusal, refusal, StringComparison.Ordinal))
        {
            return;
        }

        Text = text;
        Spoken = spoken;
        Refusal = refusal;
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(Spoken));
        OnPropertyChanged(nameof(Refusal));
        OnPropertyChanged(nameof(CanChoose));
        OnPropertyChanged(nameof(Tip));
    }

    private void OnChoiceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BuilderChoice.IsChosen))
        {
            OnPropertyChanged(nameof(IsChosen));
        }
    }
}
