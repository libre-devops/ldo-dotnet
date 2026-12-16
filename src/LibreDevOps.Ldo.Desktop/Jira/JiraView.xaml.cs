using System.Windows;
using System.Windows.Controls;
using LibreDevOps.Ldo.App.Jira;

namespace LibreDevOps.Ldo.Desktop.Jira;

/// <summary>The Jira page: the site, the account, the token, and an issue looked up.</summary>
public sealed partial class JiraView : UserControl
{
    /// <summary>Makes the view.</summary>
    public JiraView() => InitializeComponent();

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
