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
    public const double Smallest = Least / 10.0;

    /// <summary>The largest zoom.</summary>
    public const double Largest = Most / 10.0;

    // The zoom is held in whole tenths, so that steps never drift and compare exactly.
    private const int Least = 8;
    private const int Most = 20;
    private const int Actual = 10;

    private readonly Action<double> keep;
    private int tenths;

    /// <summary>Starts at a zoom.</summary>
    /// <param name="level">The zoom, 1 for the actual size: held between the smallest and the largest.</param>
    /// <param name="keep">Keeps a changed zoom for next time; nothing when null.</param>
    public ZoomViewModel(double level = 1.0, Action<double>? keep = null)
    {
        tenths = Held(level);
        this.keep = keep ?? (_ => { });
    }

    /// <summary>The zoom, 1 for the actual size.</summary>
    public double Level => tenths / 10.0;

    /// <summary>The zoom as a percentage.</summary>
    public string LevelText => AppTexts.SettingsZoomLevel.Format(new TextValue("percent", (tenths * 10).ToString(CultureInfo.InvariantCulture)));

    private bool CanZoomIn => tenths < Most;

    private bool CanZoomOut => tenths > Least;

    private bool IsZoomed => tenths != Actual;

    [RelayCommand(CanExecute = nameof(CanZoomIn))]
    private void ZoomIn() => Set(tenths + 1);

    [RelayCommand(CanExecute = nameof(CanZoomOut))]
    private void ZoomOut() => Set(tenths - 1);

    [RelayCommand(CanExecute = nameof(IsZoomed))]
    private void Reset() => Set(Actual);

    private void Set(int wanted)
    {
        int held = Math.Clamp(wanted, Least, Most);
        if (held == tenths)
        {
            return;
        }

        tenths = held;
        OnPropertyChanged(nameof(Level));
        OnPropertyChanged(nameof(LevelText));
        ZoomInCommand.NotifyCanExecuteChanged();
        ZoomOutCommand.NotifyCanExecuteChanged();
        ResetCommand.NotifyCanExecuteChanged();
        keep(Level);
    }

    // Anything not a number is the actual size.
    private static int Held(double level) =>
        double.IsFinite(level) ? (int)Math.Clamp(Math.Round(level * 10), Least, Most) : Actual;
}
