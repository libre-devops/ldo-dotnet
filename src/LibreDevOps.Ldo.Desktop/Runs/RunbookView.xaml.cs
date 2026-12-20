using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;

namespace LibreDevOps.Ldo.Desktop.Runs;

/// <summary>The runbook page: the run button, the diagram of steps, and the chosen step opened up.</summary>
public sealed partial class RunbookView : UserControl
{
    /// <summary>
    /// Below this width, at a text size of 100%, the page is narrow for its text: the run history
    /// goes under the chosen step's panel, which takes the page's width. The width grows with the
    /// text size (1500 at 150%), so the rule holds at any size: a window snapped to half a 1920
    /// screen is narrow at 100%, and a 1280 one at 150%.
    /// </summary>
    public const double NarrowBelow = 1000;

    /// <summary>Whether the page is narrow for its text.</summary>
    public static readonly DependencyProperty IsNarrowProperty = DependencyProperty.Register(nameof(IsNarrow), typeof(bool), typeof(RunbookView));

    // How much larger than at 100% words are drawn: taken by name, so a change of text size is
    // followed as a change of width is.
    private static readonly DependencyProperty TextScaleProperty = DependencyProperty.Register(
        "TextScale", typeof(double), typeof(RunbookView), new PropertyMetadata(1.0, (sender, _) => ((RunbookView)sender).Fit()));

    /// <summary>Makes the view.</summary>
    public RunbookView()
    {
        InitializeComponent();
        SetResourceReference(TextScaleProperty, "Text.Scale");
        SizeChanged += (_, _) => Fit();
    }

    /// <summary>Gets whether the page is narrow for its text, which the layout follows.</summary>
    public bool IsNarrow
    {
        get => (bool)GetValue(IsNarrowProperty);
        private set => SetValue(IsNarrowProperty, value);
    }

    private void Fit() => IsNarrow = ActualWidth > 0 && ActualWidth < NarrowBelow * (double)GetValue(TextScaleProperty);

    // What waits for the person's answer is read out as it changes, wherever the keyboard is: a
    // screen reader would not hear it otherwise. An element with no automation peer cannot be read
    // out, and is left alone.
    private void OnSaid(object sender, DataTransferEventArgs e)
    {
        if (sender is TextBlock { Text.Length: > 0 } said && UIElementAutomationPeer.CreatePeerForElement(said) is { } peer)
        {
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
