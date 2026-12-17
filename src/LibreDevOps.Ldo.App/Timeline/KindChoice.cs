using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Timeline;

/// <summary>One kind of event on the Timeline page, on or off, with how many of it the last read found.</summary>
/// <param name="kind">The kind.</param>
/// <param name="text">What its chip says.</param>
public sealed partial class KindChoice(TimelineKind kind, string text) : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>The kind.</summary>
    public TimelineKind Kind { get; } = kind;

    /// <summary>What its chip says.</summary>
    public string Text { get; } = text;

    /// <summary>Whether it is asked for and shown.</summary>
    [ObservableProperty]
    public partial bool IsOn { get; set; } = true;

    /// <summary>How many of it the last read found, or empty before a read or when it was not asked for.</summary>
    [ObservableProperty]
    public partial string CountText { get; set; } = string.Empty;
}
