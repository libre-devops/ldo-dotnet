using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>One day's chip in a schedule's form, on or off: any number of days may be on.</summary>
public sealed class ScheduleDayViewModel : ObservableObject
{
    private bool on;

    /// <summary>Makes the chip.</summary>
    /// <param name="day">The day, one of the week's.</param>
    /// <param name="isOn">Whether it starts on.</param>
    public ScheduleDayViewModel(ScheduleDays day, bool isOn)
    {
        Day = day;
        Text = ScheduleWords.ShortName(day);
        Spoken = ScheduleWords.FullName(day);
        on = isOn;
    }

    /// <summary>The day.</summary>
    public ScheduleDays Day { get; }

    /// <summary>What the chip says, such as Mon.</summary>
    public string Text { get; }

    /// <summary>What a screen reader says for it, such as Monday.</summary>
    public string Spoken { get; }

    /// <summary>Whether the schedule runs on it.</summary>
    public bool IsOn
    {
        get => on;
        internal set => SetProperty(ref on, value);
    }

    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its full name.</returns>
    public override string ToString() => Spoken;
}
