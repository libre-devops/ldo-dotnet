using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

[TestClass]
public sealed class PaletteTests : DemoTest
{
    [TestMethod]
    public void Ctrl_k_opens_the_palette_with_the_keyboard_in_its_box_and_escape_closes_it()
    {
        App.Window.SetFocus();
        Input.Press(Input.Control, Input.K);
        _ = App.WaitForKeyboard("PaletteQuery");
        Input.Type("hunt");

        Input.Press(Input.Escape);
        App.WaitUntil(() => AutomationElement.FocusedElement?.Current.AutomationId != "PaletteQuery", "the palette closed");
    }
}
