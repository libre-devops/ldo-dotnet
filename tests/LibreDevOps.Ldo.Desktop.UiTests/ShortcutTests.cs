using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// As a person does as the app opens, before clicking anything in it: the keys work, and what they
// open takes the keyboard, so typing goes straight into it.
[TestClass]
public sealed class ShortcutTests : DemoTest
{
    [TestMethod]
    public void Ctrl_k_opens_the_palette_with_the_keyboard_in_its_box_and_escape_closes_it()
    {
        App.Window.SetFocus();
        App.Keys("^k", "opening the palette");
        _ = App.WaitForKeyboard("PaletteQuery");
        App.Type("hunt", "typing in the palette");
        Picture("typed");

        App.Keys("{ESC}", "closing the palette");
        App.WaitUntil(() => AutomationElement.FocusedElement?.Current.AutomationId != "PaletteQuery", "the palette closed");
    }

    [TestMethod]
    public void Ctrl_p_opens_the_profiles_with_the_keyboard_in_their_filter_and_escape_closes_them()
    {
        App.Window.SetFocus();
        App.Keys("^p", "opening the profiles");
        _ = App.WaitForKeyboard("ProfilesQuery");
        App.Type("contoso", "typing in the filter");
        Picture("typed");

        App.Keys("{ESC}", "closing the profiles");
        App.WaitUntil(() => AutomationElement.FocusedElement?.Current.AutomationId != "ProfilesQuery", "the profiles closed");
    }
}
