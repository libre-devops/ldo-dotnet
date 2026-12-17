using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>One of a row of chips, of which one is chosen.</summary>
/// <param name="value">What it stands for.</param>
/// <param name="text">What the chip says.</param>
public sealed partial class Choice(int value, string text) : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>What it stands for.</summary>
    public int Value { get; } = value;

    /// <summary>What the chip says.</summary>
    public string Text { get; } = text;

    /// <summary>Whether it is chosen.</summary>
    [ObservableProperty]
    public partial bool IsChosen { get; set; }

    /// <summary>A row of chips.</summary>
    /// <param name="choices">The chips, one of them chosen.</param>
    /// <returns>The row.</returns>
    public static IReadOnlyList<Choice> Siblings(params Choice[] choices) => choices;
}
