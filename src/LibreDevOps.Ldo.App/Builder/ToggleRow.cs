using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A row of chips any number of which may be on, after one that stands for none of them: a step's
/// service sources, after Any. Pressing a chip turns it on or off, and pressing the first turns the
/// rest off. The first is on while no other is.
/// </summary>
public sealed partial class ToggleRow : ObservableObject
{
    private readonly List<ToggleChoice> choices;

    /// <summary>Makes the row.</summary>
    /// <param name="none">The chip for none of them, such as Any.</param>
    /// <param name="offered">The chips, in order.</param>
    /// <param name="on">The values on; one not offered is left out.</param>
    /// <param name="label">What the row sets, as its label says, for a screen reader to say before each chip; null for none.</param>
    public ToggleRow(ToggleChoice none, IEnumerable<ToggleChoice> offered, IEnumerable<string> on, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(none);
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentNullException.ThrowIfNull(on);
        choices = [none, .. offered];
        HashSet<string> wanted = [.. on];
        foreach (ToggleChoice choice in choices)
        {
            if (label is { Length: > 0 })
            {
                choice.Spoken = AppTexts.SpokenFact.Format(new TextValue("label", label), new TextValue("value", choice.Text));
            }

            choice.IsOn = choice != none && wanted.Contains(choice.Value);
        }

        Mark();
    }

    /// <summary>Raised when a chip is turned on or off.</summary>
    public event EventHandler? Changed;

    /// <summary>The chips: the one for none of them, then the rest.</summary>
    public IReadOnlyList<ToggleChoice> Choices => choices;

    /// <summary>The values on, in the chips' order; empty while the first is on.</summary>
    public IReadOnlyList<string> Values => [.. choices.Skip(1).Where(choice => choice.IsOn).Select(choice => choice.Value)];

    /// <summary>The words of the chips on, in order; empty while the first is on.</summary>
    public IReadOnlyList<string> Texts => [.. choices.Skip(1).Where(choice => choice.IsOn).Select(choice => choice.Text)];

    [RelayCommand]
    private void Toggle(ToggleChoice? choice)
    {
        if (choice is null || !choices.Contains(choice) || (choice == choices[0] && choice.IsOn))
        {
            return;
        }

        if (choice == choices[0])
        {
            foreach (ToggleChoice each in choices)
            {
                each.IsOn = false;
            }
        }
        else
        {
            choice.IsOn = !choice.IsOn;
        }

        Mark();
        OnPropertyChanged(nameof(Values));
        OnPropertyChanged(nameof(Texts));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // The first is on while no other is.
    private void Mark() => choices[0].IsOn = choices.Skip(1).All(choice => !choice.IsOn);
}
