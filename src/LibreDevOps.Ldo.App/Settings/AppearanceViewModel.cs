using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The theme, the code's colours, the fonts and the text size, chosen on the Settings page,
/// applied at once and kept for next time. What Windows is set to (light or dark apps, a contrast theme) is told to it by the
/// window, which draws the app.
/// </summary>
public sealed partial class AppearanceViewModel : ObservableObject
{
    private readonly Action<ThemeChoice, CodeColours> keep;

    /// <summary>Starts with a look.</summary>
    /// <param name="theme">The theme chosen.</param>
    /// <param name="code">The code's colours.</param>
    /// <param name="keep">Keeps a change for next time; nothing when null.</param>
    /// <param name="text">The fonts and the text size; the app's own, as Windows' size, when null.</param>
    public AppearanceViewModel(ThemeChoice theme = ThemeChoice.System, CodeColours code = CodeColours.App, Action<ThemeChoice, CodeColours>? keep = null, TextViewModel? text = null)
    {
        this.keep = keep ?? ((_, _) => { });
        Text = text ?? new TextViewModel(() => []);
        chosenTheme = theme;
        chosenCode = code;
        Themes =
        [
            new(ThemeChoice.System, AppTexts.SettingsThemeSystem.Format(), () => Theme, value => Theme = value),
            new(ThemeChoice.Light, AppTexts.SettingsThemeLight.Format(), () => Theme, value => Theme = value),
            new(ThemeChoice.Dark, AppTexts.SettingsThemeDark.Format(), () => Theme, value => Theme = value),
        ];
        Codes =
        [
            new(CodeColours.App, AppTexts.SettingsCodeApp.Format(), () => Code, value => Code = value, AppTexts.SettingsCodeAppAbout.Format()),
            new(CodeColours.Soft, AppTexts.SettingsCodeSoft.Format(), () => Code, value => Code = value, AppTexts.SettingsCodeSoftAbout.Format()),
            new(CodeColours.ColourSafe, AppTexts.SettingsCodeColourSafe.Format(), () => Code, value => Code = value, AppTexts.SettingsCodeColourSafeAbout.Format()),
            new(CodeColours.Plain, AppTexts.SettingsCodePlain.Format(), () => Code, value => Code = value, AppTexts.SettingsCodePlainAbout.Format()),
        ];
    }

    private ThemeChoice chosenTheme;
    private CodeColours chosenCode;

    /// <summary>The theme chosen.</summary>
    public ThemeChoice Theme
    {
        get => chosenTheme;
        set
        {
            if (SetProperty(ref chosenTheme, value))
            {
                Refresh(Themes);
                keep(chosenTheme, chosenCode);
            }
        }
    }

    /// <summary>The code's colours.</summary>
    public CodeColours Code
    {
        get => chosenCode;
        set
        {
            if (SetProperty(ref chosenCode, value))
            {
                Refresh(Codes);
                keep(chosenTheme, chosenCode);
            }
        }
    }

    /// <summary>The fonts and the text size.</summary>
    public TextViewModel Text { get; }

    /// <summary>The themes to choose from.</summary>
    public IReadOnlyList<LookOption<ThemeChoice>> Themes { get; }

    /// <summary>The code's colours to choose from.</summary>
    public IReadOnlyList<LookOption<CodeColours>> Codes { get; }

    /// <summary>The theme drawn now: the one chosen, or Windows' own when following it.</summary>
    [ObservableProperty]
    public partial Theme Drawn { get; set; }

    /// <summary>
    /// Whether Windows' contrast theme is on. The app is then drawn in Windows' colours, and
    /// neither choice makes a difference until it is off.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChoose))]
    public partial bool WindowsContrast { get; set; }

    /// <summary>Whether the choices make a difference: not while Windows' contrast theme is on.</summary>
    public bool CanChoose => !WindowsContrast;

    private static void Refresh<T>(IReadOnlyList<LookOption<T>> options)
        where T : struct, Enum
    {
        foreach (LookOption<T> option in options)
        {
            option.Refresh();
        }
    }
}
