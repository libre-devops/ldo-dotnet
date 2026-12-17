using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The Settings page's part for Microsoft's KQL parser: the switch that turns it on, what it is and
/// whose, and its licence, which the person accepts by turning it on.
/// </summary>
/// <param name="checks">The app's choice of checks, which the switch changes.</param>
/// <param name="licence">Reads the licence shipped beside the app; null when it cannot be read.</param>
public sealed partial class KqlParserViewModel(KqlChecks checks, Func<string?> licence) : ObservableObject
{
    /// <summary>The app's choice of checks.</summary>
    public KqlChecks Checks { get; } = checks ?? throw new ArgumentNullException(nameof(checks));

    /// <summary>Whether the licence is shown.</summary>
    [ObservableProperty]
    public partial bool ShowsLicence { get; set; }

    /// <summary>The licence's text, read once it is first shown, or where to find it when it cannot be read.</summary>
    public string LicenceText => field ??= licence() ?? AppTexts.KqlParserLicenceMissing.Format();

    partial void OnShowsLicenceChanged(bool value) => OnPropertyChanged(nameof(LicenceText));
}
