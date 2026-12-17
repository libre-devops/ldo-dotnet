using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using LibreDevOps.Ldo.App.Jira;

namespace LibreDevOps.Ldo.Desktop.Jira;

/// <summary>The Jira page: the site, the account, the token, and an issue looked up.</summary>
public sealed partial class JiraView : UserControl
{
    /// <summary>Makes the view.</summary>
    public JiraView()
    {
        InitializeComponent();
        DataContextChanged += (_, change) =>
        {
            if (change.OldValue is JiraPageViewModel before)
            {
                before.PropertyChanged -= OnPageChanged;
            }

            if (change.NewValue is JiraPageViewModel after)
            {
                after.PropertyChanged += OnPageChanged;
            }
        };
    }

    // The change panel takes the keyboard when it opens, as a dialogue would.
    private void OnChangeShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _ = Dispatcher.BeginInvoke(() => ChangeLayer.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Input);
        }
    }

    // An issue chosen from a search is shown in the card above the list: bring it into view.
    private void OnPageChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName == nameof(JiraPageViewModel.Issue) && sender is JiraPageViewModel { HasIssue: true })
        {
            IssueCard.BringIntoView();
        }
    }

    // A password box never gives its text to a binding, so it is handed over here, once, and the
    // box is cleared at once: the token is not left in the page.
    private void OnUseToken(object sender, RoutedEventArgs e)
    {
        if (DataContext is JiraPageViewModel page)
        {
            string token = Token.Password;
            Token.Clear();
            page.UseTokenCommand.Execute(token);
        }
    }
}
