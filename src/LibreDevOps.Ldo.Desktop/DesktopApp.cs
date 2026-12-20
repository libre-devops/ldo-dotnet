using System.Windows;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo.Words;
using LibreDevOps.Ldo.Desktop.Themes;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>The application: it loads the words and the look before any view is made.</summary>
public sealed class DesktopApp : Application
{
    /// <summary>Makes the application.</summary>
    public DesktopApp()
    {
        TextCatalogue.Load(typeof(CoreTexts), typeof(AppTexts), typeof(CloudTexts), typeof(AtlassianTexts), typeof(DemoTexts));

        // A view looks its colours up when it is made, so the theme goes in first.
        Uri theme = new("/LibreDevOps.Ldo.Desktop;component/Themes/Theme.xaml", UriKind.Relative);
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = theme });

        // The dark, until the look the person chose is followed (Program): a test's views, which
        // never ask Windows, are always drawn the same. Nothing moves until then either (Motion).
        Appearance.Paint(Resources, Palettes.For(Theme.Dark, CodeColours.App));
        Appearance.PaintText(Resources, textFont: null, codeFont: null, size: 100);
    }
}
