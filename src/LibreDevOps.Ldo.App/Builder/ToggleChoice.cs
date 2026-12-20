using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>One chip in a row any number of which may be on: a service source, or the row's Any.</summary>
/// <param name="value">What it stands for, as the settings file writes it; empty for the row's Any.</param>
/// <param name="text">What it says.</param>
public sealed partial class ToggleChoice(string value, string text) : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>What it stands for.</summary>
    public string Value { get; } = value;

    /// <summary>What it says.</summary>
    public string Text { get; } = text;

    /// <summary>What a screen reader says for it: its row's label, then its own words. Its own words when its row has no label.</summary>
    public string Spoken { get; internal set; } = text;

    /// <summary>Whether it is on. Its row turns it on and off as its chip is pressed (<see cref="ToggleRow.ToggleCommand" />).</summary>
    [ObservableProperty]
    public partial bool IsOn { get; internal set; }
}
