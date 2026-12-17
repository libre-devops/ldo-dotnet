using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LibreDevOps.Ldo.Desktop.Parts;

/// <summary>A page's title, with a (?) beside it that opens what the page is for.</summary>
public sealed partial class PageTitle : UserControl
{
    /// <summary>The property behind <see cref="Title" />.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(PageTitle), new PropertyMetadata(string.Empty));

    /// <summary>The property behind <see cref="About" />.</summary>
    public static readonly DependencyProperty AboutProperty = DependencyProperty.Register(
        nameof(About), typeof(string), typeof(PageTitle), new PropertyMetadata(string.Empty));

    /// <summary>Makes the title.</summary>
    public PageTitle()
    {
        InitializeComponent();
        PreviewKeyDown += OnKey;
    }

    /// <summary>The page's title.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>What the page is for, shown when the (?) is chosen; no (?) when empty.</summary>
    public string About
    {
        get => (string)GetValue(AboutProperty);
        set => SetValue(AboutProperty, value);
    }

    // While it is open, a click on the (?) only closes it: without this the click outside would
    // close it and the same click would then open it again.
    private void OnAboutOpened(object? sender, EventArgs e) => AboutButton.IsHitTestVisible = false;

    private void OnAboutClosed(object? sender, EventArgs e) => AboutButton.IsHitTestVisible = true;

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && AboutPopup.IsOpen)
        {
            AboutPopup.IsOpen = false;
            e.Handled = true;
        }
    }
}
