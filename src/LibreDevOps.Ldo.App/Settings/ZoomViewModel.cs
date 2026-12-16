using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>How large the whole window is drawn, from 80% to 200% in steps of 10, kept for next time.</summary>
public sealed partial class ZoomViewModel : ObservableObject
{
    /// <summary>The smallest zoom.</summary>
    public const double Smallest = 0.8;

    /// <summary>The largest zoom.</summary>
    public const double Largest = 2.0;

    private readonly Action<double> keep;

    /// <summary>Starts at a zoom.</summary>
    /// <param name="level">The zoom, 1 for the actual size: held between the smallest and the largest.</param>
    /// <param name="keep">Keeps a changed zoom for next time; nothing when null.</param>
    public ZoomViewModel(double level = 1.0, Action<double>? keep = null)
    {
        Level = Held(level);
        this.keep = keep ?? (_ => { });
    }

    /// <summary>The zoom, 1 for the actual size.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LevelText))]
    [NotifyCanExecuteChangedFor(nameof(ZoomInCommand), nameof(ZoomOutCommand), nameof(ResetCommand))]
    public partial double Level { get; private set; }

    /// <summary>The zoom as a percentage.</summary>
    public string LevelText => AppTexts.SettingsZoomLevel.Format(new TextValue("percent", Math.Round(Level * 100).ToString(CultureInfo.InvariantCulture)));

    private bool CanZoomIn => Level < Largest;

    private bool CanZoomOut => Level > Smallest;

    private bool IsZoomed => Level != 1.0;

    [RelayCommand(CanExecute = nameof(CanZoomIn))]
    private void ZoomIn() => Set(Level + 0.1);

    [RelayCommand(CanExecute = nameof(CanZoomOut))]
    private void ZoomOut() => Set(Level - 0.1);

    [RelayCommand(CanExecute = nameof(IsZoomed))]
    private void Reset() => Set(1.0);

    private void Set(double level)
    {
        double held = Held(level);
        if (held != Level)
        {
            Level = held;
            keep(held);
        }
    }

    // Whole tenths only, so that steps never drift; anything not a number is the actual size.
    private static double Held(double level) =>
        double.IsFinite(level) ? Math.Clamp(Math.Round(level * 10) / 10, Smallest, Largest) : 1.0;
}
