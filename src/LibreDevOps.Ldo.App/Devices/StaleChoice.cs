using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Devices;

/// <summary>One of the "not seen for" chips: a number of days.</summary>
public sealed partial class StaleChoice : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>Makes the chip.</summary>
    /// <param name="days">How many days.</param>
    public StaleChoice(int days)
    {
        Days = days;
        Text = AppTexts.DevicesStaleDays.Format(new TextValue("days", days));
    }

    /// <summary>How many days.</summary>
    public int Days { get; }

    /// <summary>What it says.</summary>
    public string Text { get; }

    /// <summary>Whether it is the one chosen.</summary>
    [ObservableProperty]
    public partial bool IsChosen { get; set; }
}
