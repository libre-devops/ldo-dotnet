using System.Globalization;
using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

/// <summary>Every palette, in every theme with every set of code colours, meets WCAG 2.2's AA.</summary>
[TestClass]
public sealed class PalettesTests
{
    private static readonly string[] Kinds = ["Success", "Warning", "Danger", "Info"];
    private static readonly string[] Bands = ["Band.From", "Band.To"];
    private static readonly string[] Fills = ["Accent.Fill", "Accent.Fill.Hover", "Accent.Fill.Pressed"];
    private static readonly string[] Outlines = ["Border.Strong", "Accent"];

    // AA: 4.5 to 1 for words, 3 to 1 for the edge of a control (WCAG 1.4.3 and 1.4.11).
    private const double Words = 4.5;
    private const double Edges = 3.0;

    private static readonly string[] Grounds = ["Bg.Base", "Bg.Raised", "Bg.Subtle"];

    private static readonly string[] Texts =
        ["Text.Primary", "Text.Secondary", "Text.Muted", "Text.Accent", "Success.Text", "Warning.Text", "Danger.Text", "Info.Text"];

    public static IEnumerable<object[]> Looks =>
        from theme in Enum.GetValues<Theme>()
        from code in Enum.GetValues<CodeColours>()
        select new object[] { theme, code };

    [TestMethod]
    [DynamicData(nameof(Looks))]
    public void Every_name_has_a_colour_that_reads(Theme theme, CodeColours code)
    {
        IReadOnlyDictionary<string, string> colours = Palettes.For(theme, code);

        CollectionAssert.AreEquivalent(Palettes.Names.ToArray(), colours.Keys.ToArray());
        Assert.IsTrue(colours.Values.All(colour => Parse(colour) is not null), "Each is #RRGGBB or #AARRGGBB.");
    }

    [TestMethod]
    [DynamicData(nameof(Looks))]
    public void Words_and_code_stand_out_from_every_ground(Theme theme, CodeColours code)
    {
        IReadOnlyDictionary<string, string> colours = Palettes.For(theme, code);
        List<string> faint = [];
        foreach (string text in Texts.Concat(Palettes.CodeNames))
        {
            foreach (string ground in Grounds)
            {
                Expect(faint, colours, text, ground, Words);
            }
        }

        Assert.IsEmpty(faint, string.Join(Environment.NewLine, faint));
    }

    [TestMethod]
    [DynamicData(nameof(Looks))]
    public void Words_on_a_tint_on_the_accent_and_in_the_header_stand_out(Theme theme, CodeColours code)
    {
        IReadOnlyDictionary<string, string> colours = Palettes.For(theme, code);
        List<string> faint = [];
        foreach (string kind in Kinds)
        {
            Expect(faint, colours, $"{kind}.Text", Over(colours[$"{kind}.Tint"], colours["Bg.Raised"]), Words);
            Expect(faint, colours, $"{kind}.Text", Over(colours[$"{kind}.Tint"], colours["Bg.Base"]), Words);
        }

        Expect(faint, colours, "Text.Accent", Over(colours["Accent.Tint"], colours["Bg.Raised"]), Words);
        Expect(faint, colours, "Text.Primary", Over(colours["Neutral.Tint"], colours["Bg.Raised"]), Words);
        foreach (string fill in Fills)
        {
            Expect(faint, colours, "Text.OnAccent", fill, Words);
        }

        foreach (string band in Bands)
        {
            Expect(faint, colours, "Text.Primary", Over(colours["Glass.Fill"], colours[band]), Words);
            Expect(faint, colours, "Text.Accent", Over(colours["Glass.Fill"], colours[band]), Words);
        }

        Assert.IsEmpty(faint, string.Join(Environment.NewLine, faint));
    }

    [TestMethod]
    [DynamicData(nameof(Looks))]
    public void A_controls_edge_and_the_focus_stand_out_from_every_ground(Theme theme, CodeColours code)
    {
        IReadOnlyDictionary<string, string> colours = Palettes.For(theme, code);
        List<string> faint = [];
        foreach (string edge in Outlines)
        {
            foreach (string ground in Grounds)
            {
                Expect(faint, colours, edge, ground, Edges);
            }
        }

        Assert.IsEmpty(faint, string.Join(Environment.NewLine, faint));
    }

    [TestMethod]
    public void Plain_code_is_one_colour_with_comments_set_apart()
    {
        foreach (Theme theme in Enum.GetValues<Theme>())
        {
            IReadOnlyDictionary<string, string> colours = Palettes.For(theme, CodeColours.Plain);
            string[] kinds = ["Syntax.Keyword", "Syntax.Literal", "Syntax.Function", "Syntax.Number"];

            Assert.IsTrue(kinds.All(kind => colours[kind] == colours["Syntax.Text"]), $"{theme}: one colour.");
            Assert.AreNotEqual(colours["Syntax.Text"], colours["Syntax.Comment"], $"{theme}: comments set apart.");
        }
    }

    [TestMethod]
    public void The_light_theme_is_light_and_the_dark_dark()
    {
        Assert.IsGreaterThan(0.8, Luminance(Palettes.For(Theme.Light, CodeColours.App)["Bg.Raised"]));
        Assert.IsLessThan(0.05, Luminance(Palettes.For(Theme.Dark, CodeColours.App)["Bg.Raised"]));
    }

    private static void Expect(List<string> faint, IReadOnlyDictionary<string, string> colours, string text, string ground, double least) =>
        Expect(faint, colours, text, ground, colours[ground], least);

    private static void Expect(List<string> faint, IReadOnlyDictionary<string, string> colours, string text, (string Name, string Colour) ground, double least) =>
        Expect(faint, colours, text, ground.Name, ground.Colour, least);

    private static void Expect(List<string> faint, IReadOnlyDictionary<string, string> colours, string text, string groundName, string ground, double least)
    {
        double ratio = Contrast(colours[text], ground);
        if (ratio < least)
        {
            faint.Add($"{text} on {groundName}: {ratio:F2} to 1, under {least}");
        }
    }

    // A tint laid over a ground, as the eye sees the two.
    private static (string Name, string Colour) Over(string tint, string ground)
    {
        (double alpha, double[] top) = Parse(tint)!.Value;
        (_, double[] below) = Parse(ground)!.Value;
        string mixed = "#" + string.Concat(Enumerable.Range(0, 3).Select(i => ((int)Math.Round((top[i] * alpha) + (below[i] * (1 - alpha)))).ToString("x2", CultureInfo.InvariantCulture)));
        return ($"{tint} over {ground}", mixed);
    }

    // WCAG's contrast ratio and relative luminance.
    private static double Contrast(string one, string other)
    {
        double a = Luminance(one);
        double b = Luminance(other);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string colour)
    {
        double[] rgb = Parse(colour)!.Value.Channels;
        double[] linear = [.. rgb.Select(channel => channel / 255 <= 0.03928 ? channel / 255 / 12.92 : Math.Pow(((channel / 255) + 0.055) / 1.055, 2.4))];
        return (0.2126 * linear[0]) + (0.7152 * linear[1]) + (0.0722 * linear[2]);
    }

    private static (double Alpha, double[] Channels)? Parse(string colour)
    {
        if (colour is not ['#', .. string hex] || hex.Length is not (6 or 8) || !hex.All(char.IsAsciiHexDigit))
        {
            return null;
        }

        double alpha = hex.Length == 8 ? int.Parse(hex[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0 : 1.0;
        string rgb = hex[^6..];
        return (alpha, [.. Enumerable.Range(0, 3).Select(i => (double)int.Parse(rgb.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture))]);
    }
}
