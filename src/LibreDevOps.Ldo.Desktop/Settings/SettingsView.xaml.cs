using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.Desktop.Settings;

/// <summary>The Settings page: the zoom, the scheduled runbooks, the APIs' passwords and tokens, the keys the app answers to, and what the app is.</summary>
public sealed partial class SettingsView : UserControl
{
    // Set by Add schedule and Edit as they are pressed: the form they open takes the keyboard.
    // A form found open as the page comes back into sight leaves the keyboard where it is.
    private bool opening;

    // Set by an API's Set password... or Set token... as it is pressed: its form's box takes the keyboard.
    private bool openingApi;

    /// <summary>Makes the view.</summary>
    public SettingsView() => InitializeComponent();

    private void OnScheduleFormOpening(object sender, RoutedEventArgs e) => opening = true;

    private void OnApiFormOpening(object sender, RoutedEventArgs e) => openingApi = true;

    // A password box never gives its text to a binding, so it is handed over here, once, and the
    // box is cleared at once: the password or token is not left in the page.
    private static void Save(PasswordBox box)
    {
        if (box.DataContext is ApiRowViewModel row)
        {
            string secret = box.Password;
            box.Clear();
            row.SaveCommand.Execute(secret);
        }
    }

    private void OnApiSave(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: PasswordBox box })
        {
            Save(box);
        }
    }

    // Enter saves, as Save does; Esc closes the form, as Cancel does.
    private void OnApiSecretKey(object sender, KeyEventArgs e)
    {
        if (sender is not PasswordBox { DataContext: ApiRowViewModel row } box)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            Save(box);
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            box.Clear();
            row.CancelCommand.Execute(null);
        }
    }

    // A form opened by its button gives the keyboard to its box. Whenever it goes out of sight,
    // closed or with the page, its box is emptied; one closed hands the keyboard back to its
    // API's buttons, so the keyboard is never left on nothing.
    private void OnApiFormShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: PasswordBox box } form)
        {
            return;
        }

        if (e.NewValue is true)
        {
            if (openingApi)
            {
                openingApi = false;
                _ = Dispatcher.BeginInvoke(() => box.Focus(), DispatcherPriority.Input);
            }

            return;
        }

        box.Clear();
        if (IsVisible && form.Parent is UIElement row)
        {
            _ = Dispatcher.BeginInvoke(
                () =>
                {
                    if (!(Keyboard.FocusedElement is UIElement { IsVisible: true } focused && IsAncestorOf(focused)))
                    {
                        _ = row.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                    }
                },
                DispatcherPriority.Input);
        }
    }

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
