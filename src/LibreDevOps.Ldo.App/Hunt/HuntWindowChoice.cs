using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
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
        (Text, Span) = window switch
        {
            HuntWindow.LastHour => (AppTexts.HuntWindowHour.Format(), AppTexts.HuntSpanHour.Format()),
            HuntWindow.LastDay => (AppTexts.HuntWindowDay.Format(), AppTexts.HuntSpanDay.Format()),
            HuntWindow.LastWeek => (AppTexts.HuntWindowWeek.Format(), AppTexts.HuntSpanWeek.Format()),
            HuntWindow.LastMonth or _ => (AppTexts.HuntWindowMonth.Format(), AppTexts.HuntSpanMonth.Format()),
        };
        TextValue span = new("span", Span);
        Tip = window == HuntWindow.LastMonth ? AppTexts.HuntWindowDefaultTip.Format(span) : AppTexts.HuntWindowTip.Format(span);
    }

    /// <summary>The window.</summary>
    public HuntWindow Window { get; }

    /// <summary>Its short words, for the chip.</summary>
    public string Text { get; }

    /// <summary>How far back it looks, in words: "the last hour".</summary>
    public string Span { get; }

    /// <summary>What it means, for the chip's tooltip.</summary>
    public string Tip { get; }

    /// <summary>Whether it is the window chosen.</summary>
    [ObservableProperty]
    public partial bool IsChosen { get; set; }
}
