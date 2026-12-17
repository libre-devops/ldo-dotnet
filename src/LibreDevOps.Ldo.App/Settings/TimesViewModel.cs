using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The time zone times are shown in, chosen on the Settings page: this computer's, as Windows is
/// set, or UTC. It is applied to the app's clock at once and kept for next time.
/// </summary>
public sealed class TimesViewModel : ObservableObject
{
    private readonly ShownClock clock;
    private readonly Action<TimesChoice> keep;

    /// <summary>Starts with the clock's choice.</summary>
    /// <param name="clock">The app's clock, which the pages take their times' zone from.</param>
    /// <param name="keep">Keeps a change for next time; nothing when null.</param>
    public TimesViewModel(ShownClock clock, Action<TimesChoice>? keep = null)
    {
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.keep = keep ?? (_ => { });
        Options =
        [
            new(TimesChoice.System, AppTexts.SettingsTimesSystem.Format(), () => Chosen, value => Chosen = value),
            new(TimesChoice.Utc, AppTexts.SettingsTimesUtc.Format(), () => Chosen, value => Chosen = value),
        ];
    }

    /// <summary>The time zones to choose from.</summary>
    public IReadOnlyList<LookOption<TimesChoice>> Options { get; }

    /// <summary>The time zone chosen.</summary>
    public TimesChoice Chosen
    {
        get => clock.Times;
        set
        {
            if (clock.Times == value)
            {
                return;
            }

            clock.Times = value;
            foreach (LookOption<TimesChoice> option in Options)
            {
                option.Refresh();
            }

            OnPropertyChanged();
            keep(value);
        }
    }

    /// <summary>What the choice does, naming this computer's time zone.</summary>
    public string About => AppTexts.SettingsTimesAbout.Format(new TextValue("zone", clock.ComputerZone.DisplayName));
}
