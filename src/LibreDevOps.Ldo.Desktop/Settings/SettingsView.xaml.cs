using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace LibreDevOps.Ldo.Desktop.Settings;

/// <summary>The Settings page: the zoom, the keys the app answers to, and what the app is.</summary>
public sealed partial class SettingsView : UserControl
{
    // Set by Add schedule and Edit as they are pressed: the form they open takes the keyboard.
    // A form found open as the page comes back into sight leaves the keyboard where it is.
    private bool opening;

    /// <summary>Makes the view.</summary>
    public SettingsView() => InitializeComponent();

    private void OnScheduleFormOpening(object sender, RoutedEventArgs e) => opening = true;

    // A schedule's form opened by its button takes the keyboard to its first chip; one closed, by
    // Add, Save, Cancel or Esc, hands it to Add schedule, so the keyboard is never left on nothing.
    // A form going out of sight with the page leaves the keyboard alone.
    private void OnScheduleFormShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not ContentControl form)
        {
            return;
        }

        if (e.NewValue is true)
        {
            if (opening)
            {
                opening = false;
                _ = Dispatcher.BeginInvoke(() => form.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Input);
            }

            return;
        }

        if (IsVisible)
        {
            _ = Dispatcher.BeginInvoke(
                () =>
                {
                    // The keyboard was on the form: WPF leaves it nowhere, or hands it to whatever holds the page.
                    if (AddSchedule.IsVisible && !(Keyboard.FocusedElement is UIElement { IsVisible: true } focused && IsAncestorOf(focused)))
                    {
                        _ = AddSchedule.Focus();
                    }
                },
                DispatcherPriority.Input);
        }
    }
}
