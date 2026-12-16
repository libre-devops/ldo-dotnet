using System.Collections.Frozen;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The colours the app is drawn in, by name, as #RRGGBB or #AARRGGBB: the dark and the light, and
/// the code's colours in each. The view gives each name to a brush; the contrast between them is
/// checked by tests, to WCAG's AA.
/// </summary>
public static class Palettes
{
    /// <summary>The names the code's colours go by. First: the names below are made from them.</summary>
    public static IReadOnlyList<string> CodeNames { get; } =
        ["Syntax.Text", "Syntax.Keyword", "Syntax.Literal", "Syntax.Comment", "Syntax.Function", "Syntax.Number"];

    /// <summary>The names every palette gives a colour to.</summary>
    public static IReadOnlyList<string> Names { get; } =
    [
        "Bg.Base", "Bg.Raised", "Bg.Subtle", "Band.From", "Band.To", "Glass.Fill", "Glass.Border", "Scrim", "Scrim.Soft",
        "Text.Primary", "Text.Secondary", "Text.Muted", "Text.Accent", "Text.OnAccent",
        "Border.Default", "Border.Strong",
        "Accent", "Accent.Fill", "Accent.Fill.Hover", "Accent.Fill.Pressed", "Accent.Tint",
        "Success.Text", "Success.Tint", "Warning.Text", "Warning.Tint", "Danger.Text", "Danger.Tint", "Info.Text", "Info.Tint", "Neutral.Tint",
        "Dot.Red", "Dot.Amber", "Dot.Green",
        .. CodeNames,
    ];

    private static readonly FrozenDictionary<string, string> Dark = new Dictionary<string, string>
    {
        ["Bg.Base"] = "#0d1117",
        ["Bg.Raised"] = "#161b22",
        ["Bg.Subtle"] = "#21262d",
        ["Band.From"] = "#2b0a3d",
        ["Band.To"] = "#180422",
        ["Glass.Fill"] = "#1FFFFFFF",
        ["Glass.Border"] = "#2EFFFFFF",
        ["Scrim"] = "#A0000000",
        ["Scrim.Soft"] = "#60000000",
        ["Text.Primary"] = "#f0f6fc",
        ["Text.Secondary"] = "#b1bac4",
        ["Text.Muted"] = "#8b939d",
        ["Text.Accent"] = "#a78bfa",
        ["Text.OnAccent"] = "#ffffff",
        ["Border.Default"] = "#30363d",
        ["Border.Strong"] = "#7d8590",
        ["Accent"] = "#8b5cf6",
        ["Accent.Fill"] = "#7c3aed",
        ["Accent.Fill.Hover"] = "#6d28d9",
        ["Accent.Fill.Pressed"] = "#5b21b6",
        ["Accent.Tint"] = "#268B5CF6",
        ["Success.Text"] = "#3fb950",
        ["Success.Tint"] = "#262EA043",
        ["Warning.Text"] = "#d29922",
        ["Warning.Tint"] = "#26D29922",
        ["Danger.Text"] = "#f85149",
        ["Danger.Tint"] = "#1FF85149",
        ["Info.Text"] = "#58a6ff",
        ["Info.Tint"] = "#26388BFD",
        ["Neutral.Tint"] = "#267D8590",
        ["Dot.Red"] = "#ff5f57",
        ["Dot.Amber"] = "#ffbd2e",
        ["Dot.Green"] = "#28ca41",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, string> Light = new Dictionary<string, string>
    {
        ["Bg.Base"] = "#f6f8fa",
        ["Bg.Raised"] = "#ffffff",
        ["Bg.Subtle"] = "#eef1f4",
        ["Band.From"] = "#ede4fb",
        ["Band.To"] = "#f6f1fd",
        ["Glass.Fill"] = "#0D1F2328",
        ["Glass.Border"] = "#241F2328",
        ["Scrim"] = "#66000000",
        ["Scrim.Soft"] = "#33000000",
        ["Text.Primary"] = "#1f2328",
        ["Text.Secondary"] = "#424a53",
        ["Text.Muted"] = "#59636e",
        ["Text.Accent"] = "#6d28d9",
        ["Text.OnAccent"] = "#ffffff",
        ["Border.Default"] = "#d0d7de",
        ["Border.Strong"] = "#7a838e",
        ["Accent"] = "#7c3aed",
        ["Accent.Fill"] = "#7c3aed",
        ["Accent.Fill.Hover"] = "#6d28d9",
        ["Accent.Fill.Pressed"] = "#5b21b6",
        ["Accent.Tint"] = "#1F7C3AED",
        ["Success.Text"] = "#116329",
        ["Success.Tint"] = "#1F1A7F37",
        ["Warning.Text"] = "#875b00",
        ["Warning.Tint"] = "#24BF8700",
        ["Danger.Text"] = "#c21f2b",
        ["Danger.Tint"] = "#1FCF222E",
        ["Info.Text"] = "#0960c7",
        ["Info.Tint"] = "#1F0969DA",
        ["Neutral.Tint"] = "#1F59636E",
        ["Dot.Red"] = "#ff5f57",
        ["Dot.Amber"] = "#ffbd2e",
        ["Dot.Green"] = "#28ca41",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    // The code's colours, in the order of CodeNames: text, keyword, literal, comment, function, number.
    private static readonly FrozenDictionary<(CodeColours, Theme), string[]> Code = new Dictionary<(CodeColours, Theme), string[]>
    {
        [(CodeColours.App, Theme.Dark)] = ["#e6edf3", "#ff7b72", "#a5d6ff", "#8b949e", "#d2a8ff", "#79c0ff"],
        [(CodeColours.App, Theme.Light)] = ["#1f2328", "#c21f2b", "#0a3069", "#59636e", "#7340c9", "#0550ae"],
        [(CodeColours.Soft, Theme.Dark)] = ["#e6e8eb", "#e5a5c8", "#a8d8b9", "#959da7", "#c3b5f5", "#f0c38e"],
        [(CodeColours.Soft, Theme.Light)] = ["#24292f", "#9b2c6f", "#276749", "#59636e", "#5b3fa8", "#8a4b08"],
        [(CodeColours.ColourSafe, Theme.Dark)] = ["#f0f6fc", "#e69f00", "#56b4e9", "#959da7", "#d99bc0", "#f0e442"],
        [(CodeColours.ColourSafe, Theme.Light)] = ["#1f2328", "#9a5b00", "#005a8c", "#59636e", "#9c4a7a", "#6b6500"],
        [(CodeColours.Plain, Theme.Dark)] = ["#e6edf3", "#e6edf3", "#e6edf3", "#959da7", "#e6edf3", "#e6edf3"],
        [(CodeColours.Plain, Theme.Light)] = ["#1f2328", "#1f2328", "#1f2328", "#59636e", "#1f2328", "#1f2328"],
    }.ToFrozenDictionary();

    /// <summary>Every colour a theme draws with, the code's in the colours chosen.</summary>
    /// <param name="theme">Dark or light.</param>
    /// <param name="code">The code's colours.</param>
    /// <returns>A colour for every one of <see cref="Names" />.</returns>
    public static IReadOnlyDictionary<string, string> For(Theme theme, CodeColours code)
    {
        Dictionary<string, string> colours = new(theme == Theme.Light ? Light : Dark, StringComparer.Ordinal);
        string[] codes = Code[(code, theme)];
        for (int i = 0; i < CodeNames.Count; i++)
        {
            colours[CodeNames[i]] = codes[i];
        }

        return colours;
    }
}
