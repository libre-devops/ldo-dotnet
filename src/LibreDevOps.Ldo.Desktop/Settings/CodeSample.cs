using System.Windows;
using System.Windows.Controls;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Desktop.Hunt;
using LibreDevOps.Ldo.Desktop.Themes;

namespace LibreDevOps.Ldo.Desktop.Settings;

/// <summary>A line of KQL in one set of code colours, to choose between them by.</summary>
public sealed class CodeSample : Border
{
    /// <summary>The query shown: two short lines, with a part of every kind.</summary>
    public const string Query = "SigninLogs | where ResultType != \"0\"  // failed sign-ins\n| summarize count() by bin(TimeGenerated, 1h)";

    /// <summary>The property behind <see cref="Colours" />.</summary>
    public static readonly DependencyProperty ColoursProperty = DependencyProperty.Register(
        nameof(Colours), typeof(CodeColours), typeof(CodeSample), new PropertyMetadata(CodeColours.App, Changed));

    /// <summary>The property behind <see cref="Drawn" />.</summary>
    public static readonly DependencyProperty DrawnProperty = DependencyProperty.Register(
        nameof(Drawn), typeof(Theme), typeof(CodeSample), new PropertyMetadata(Theme.Dark, Changed));

    /// <summary>Makes the sample, in the app's own colours on the dark.</summary>
    public CodeSample()
    {
        KqlTextBlock line = new() { Query = Query, TextTrimming = TextTrimming.CharacterEllipsis };
        line.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Mono");
        line.SetResourceReference(TextBlock.FontSizeProperty, "Size.12");
        line.SetResourceReference(TextBlock.ForegroundProperty, "Syntax.Text");
        Child = line;
        Paint();
    }

    /// <summary>The code's colours it shows.</summary>
    public CodeColours Colours
    {
        get => (CodeColours)GetValue(ColoursProperty);
        set => SetValue(ColoursProperty, value);
    }

    /// <summary>The theme it is shown in.</summary>
    public Theme Drawn
    {
        get => (Theme)GetValue(DrawnProperty);
        set => SetValue(DrawnProperty, value);
    }

    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs change) => ((CodeSample)sender).Paint();

    // Its own colours, nearer than the app's, so the line inside takes them.
    private void Paint()
    {
        IReadOnlyDictionary<string, string> colours = Palettes.For(Drawn, Colours);
        foreach (string name in Palettes.CodeNames)
        {
            Resources[name] = Appearance.BrushOf(colours[name]);
        }
    }
}
