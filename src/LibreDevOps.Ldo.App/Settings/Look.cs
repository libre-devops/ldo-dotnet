namespace LibreDevOps.Ldo.App.Settings;

/// <summary>Dark or light: the theme the app is drawn in.</summary>
public enum Theme
{
    /// <summary>Light words on a dark ground.</summary>
    Dark,

    /// <summary>Dark words on a light ground.</summary>
    Light,
}

/// <summary>The theme the person chose: Windows' own, or one of the two.</summary>
public enum ThemeChoice
{
    /// <summary>Whatever Windows is set to for apps, followed as it changes.</summary>
    System,

    /// <summary>Always light.</summary>
    Light,

    /// <summary>Always dark.</summary>
    Dark,
}

/// <summary>The colours code (KQL, JSON) is shown in.</summary>
public enum CodeColours
{
    /// <summary>The app's own.</summary>
    App,

    /// <summary>Quieter colours, less saturated.</summary>
    Soft,

    /// <summary>Colours told apart with any common colour blindness (Okabe and Ito's).</summary>
    ColourSafe,

    /// <summary>One colour, with comments quieter.</summary>
    Plain,
}

/// <summary>The time zone the app shows times in.</summary>
public enum TimesChoice
{
    /// <summary>This computer's, as Windows is set, followed as it changes.</summary>
    System,

    /// <summary>Always UTC.</summary>
    Utc,
}

/// <summary>How the app looks for this person, kept between runs.</summary>
/// <param name="Zoom">How large the whole window is drawn, 1 for the actual size.</param>
/// <param name="Theme">The theme chosen.</param>
/// <param name="Code">The code's colours.</param>
/// <param name="TextFont">The words' font, or null for the app's own.</param>
/// <param name="CodeFont">The code's font, or null for the app's own.</param>
/// <param name="TextSize">How large words are drawn, in percent, or null to follow Windows' text size.</param>
/// <param name="Times">The time zone times are shown in.</param>
public sealed record Look(
    double Zoom = 1.0,
    ThemeChoice Theme = ThemeChoice.System,
    CodeColours Code = CodeColours.App,
    string? TextFont = null,
    string? CodeFont = null,
    int? TextSize = null,
    TimesChoice Times = TimesChoice.System)
{
    /// <summary>The word a choice of time zone is kept as.</summary>
    /// <param name="times">The choice.</param>
    /// <returns>Its word.</returns>
    public static string Word(TimesChoice times) => times == TimesChoice.Utc ? "utc" : "system";

    /// <summary>The choice of time zone a word names, or null for a word that names none.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The choice.</returns>
    public static TimesChoice? TimesFrom(string word) => word switch
    {
        "system" => TimesChoice.System,
        "utc" => TimesChoice.Utc,
        _ => null,
    };

    /// <summary>The word a theme choice is kept as.</summary>
    /// <param name="theme">The choice.</param>
    /// <returns>Its word.</returns>
    public static string Word(ThemeChoice theme) => theme switch
    {
        ThemeChoice.System => "system",
        ThemeChoice.Light => "light",
        ThemeChoice.Dark => "dark",
        _ => "system",
    };

    /// <summary>The word the code's colours are kept as.</summary>
    /// <param name="code">The colours.</param>
    /// <returns>Their word.</returns>
    public static string Word(CodeColours code) => code switch
    {
        CodeColours.App => "app",
        CodeColours.Soft => "soft",
        CodeColours.ColourSafe => "colour-safe",
        CodeColours.Plain => "plain",
        _ => "app",
    };

    /// <summary>The theme choice a word names, or null for a word that names none.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The choice.</returns>
    public static ThemeChoice? ThemeFrom(string word) => word switch
    {
        "system" => ThemeChoice.System,
        "light" => ThemeChoice.Light,
        "dark" => ThemeChoice.Dark,
        _ => null,
    };

    /// <summary>The code's colours a word names, or null for a word that names none.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The colours.</returns>
    public static CodeColours? CodeFrom(string word) => word switch
    {
        "app" => CodeColours.App,
        "soft" => CodeColours.Soft,
        "colour-safe" => CodeColours.ColourSafe,
        "plain" => CodeColours.Plain,
        _ => null,
    };
}
