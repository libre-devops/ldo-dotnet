using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// What a page is for sits behind the (?) beside its title: a click opens it, and Escape or a
// second click closes it.
[TestClass]
public sealed class PageTitleTests : DemoTest
{
    [TestMethod]
    public void The_whats_this_button_opens_what_the_page_is_for_and_escape_or_a_second_click_closes_it()
    {
        App.Invoke(App.Line("RailPage", "Hunting"), "showing Hunting");

        App.Click(DemoApp.Centre(App.InSight(About())), "opening what the page is for");
        StringAssert.StartsWith(App.Find(DemoApp.Id("PageAboutText"), "what the page is for").Current.Name, "Write KQL", StringComparison.Ordinal);
        Picture("open");
        App.Keys("{ESCAPE}", "closing it");
        App.WaitUntil(() => App.FindAll(DemoApp.Id("PageAboutText")).Count == 0, "what the page is for closed");

        App.Click(DemoApp.Centre(App.InSight(About())), "opening it again");
        _ = App.Find(DemoApp.Id("PageAboutText"), "what the page is for");
        App.Click(DemoApp.Centre(About()), "closing it with a second click");
        App.WaitUntil(() => App.FindAll(DemoApp.Id("PageAboutText")).Count == 0, "what the page is for closed and not opened again");
    }

    private System.Windows.Automation.AutomationElement About() => App.Find(DemoApp.Id("PageAbout"), "the (?) beside the title");
}
