using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>One of the windows a hunt can look back over, as a chip: short words, a tooltip, and whether it is chosen.</summary>
public sealed partial class HuntWindowChoice : ObservableObject
{
    /// <summary>Makes the choice.</summary>
    /// <param name="window">The window.</param>
    public HuntWindowChoice(HuntWindow window)
    {
        Window = window;
        (Text, Tip) = window switch
        {
            HuntWindow.LastHour => (AppTexts.HuntWindowHour.Format(), AppTexts.HuntWindowHourTip.Format()),
            HuntWindow.LastDay => (AppTexts.HuntWindowDay.Format(), AppTexts.HuntWindowDayTip.Format()),
            HuntWindow.LastWeek => (AppTexts.HuntWindowWeek.Format(), AppTexts.HuntWindowWeekTip.Format()),
            HuntWindow.LastMonth or _ => (AppTexts.HuntWindowMonth.Format(), AppTexts.HuntWindowMonthTip.Format()),
        };
    }

    /// <summary>The window.</summary>
    public HuntWindow Window { get; }

    /// <summary>Its short words, for the chip.</summary>
    public string Text { get; }

    /// <summary>What it means, for the chip's tooltip.</summary>
    public string Tip { get; }

    /// <summary>Whether it is the window chosen.</summary>
    [ObservableProperty]
    public partial bool IsChosen { get; set; }
}
