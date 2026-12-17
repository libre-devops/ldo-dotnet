using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LibreDevOps.Ldo.Desktop.Parts;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Parts;

[TestClass]
public sealed class PageTitleTests
{
    // The pop-out is never opened here: that would put a window on the desktop. The UI tests open it.
    [TestMethod]
    public void The_title_has_a_whats_this_button_that_carries_what_the_page_is_for() => UiThreadHost.Run(() =>
    {
        PageTitle title = Laid(new PageTitle { Title = "Advanced hunting", About = "Write KQL and run it." });
        ToggleButton about = (ToggleButton)title.FindName("AboutButton");
        Popup popup = (Popup)title.FindName("AboutPopup");

        Assert.AreEqual("Advanced hunting", Descendants<TextBlock>(title).First().Text);
        Assert.AreEqual((Visibility.Visible, "What's this?", "Write KQL and run it.", "PageAbout"), (about.Visibility, AutomationProperties.GetName(about), AutomationProperties.GetHelpText(about), AutomationProperties.GetAutomationId(about)));
        Assert.IsFalse(popup.IsOpen);
        Assert.IsFalse(popup.StaysOpen);
    });

    [TestMethod]
    public void A_page_with_nothing_to_say_about_itself_has_no_button() => UiThreadHost.Run(() =>
    {
        PageTitle title = Laid(new PageTitle { Title = "Morning checks" });

        Assert.AreEqual(Visibility.Collapsed, ((ToggleButton)title.FindName("AboutButton")).Visibility);
    });

    private static PageTitle Laid(PageTitle title)
    {
        title.Measure(new Size(800, 200));
        title.Arrange(new Rect(0, 0, 800, 200));
        title.UpdateLayout();
        return title;
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T found)
            {
                yield return found;
            }

            foreach (T below in Descendants<T>(child))
            {
                yield return below;
            }
        }
    }
}
