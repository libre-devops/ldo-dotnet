using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>One of the windows a hunt can look back over, as a chip: short words, a tooltip, and whether it is chosen.</summary>
public sealed partial class HuntWindowChoice : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>Makes the choice.</summary>
    /// <param name="window">The window.</param>
    /// <param name="tip">What the window means where it is chosen, with {span} for how far back; null for a hunt's.</param>
    public HuntWindowChoice(HuntWindow window, TextEntry? tip = null)
    {
        Window = window;
        Text = window switch
        {
            HuntWindow.LastHour => AppTexts.HuntWindowHour.Format(),
            HuntWindow.LastDay => AppTexts.HuntWindowDay.Format(),
            HuntWindow.LastWeek => AppTexts.HuntWindowWeek.Format(),
            HuntWindow.LastMonth or _ => AppTexts.HuntWindowMonth.Format(),
        };
        Span = HuntWindows.Span(window).ToString();
        TextValue span = new("span", Span);
        Tip = tip is not null ? tip.Format(span) : window == HuntWindow.LastMonth ? AppTexts.HuntWindowDefaultTip.Format(span) : AppTexts.HuntWindowTip.Format(span);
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
