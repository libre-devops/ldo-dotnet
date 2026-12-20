using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LibreDevOps.Ldo.Desktop.Markup;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Markup;

[TestClass]
public sealed class ClosedPickTests
{
    [TestMethod]
    public void A_key_that_would_change_a_closed_boxs_value_opens_its_list_instead()
    {
        foreach (Key key in (Key[])[Key.Down, Key.Up, Key.Right, Key.Left, Key.Home, Key.End, Key.PageDown, Key.PageUp])
        {
            Assert.IsTrue(ClosedPick.Opens(key, ModifierKeys.None, open: false, editable: false), $"{key}");
            Assert.IsTrue(ClosedPick.Opens(key, ModifierKeys.Shift, open: false, editable: false), $"Shift+{key}");
        }
    }

    [TestMethod]
    public void With_alt_or_ctrl_another_key_an_open_list_or_a_box_to_type_in_it_does_as_it_always_does()
    {
        Assert.IsFalse(ClosedPick.Opens(Key.Down, ModifierKeys.Alt, open: false, editable: false), "Alt+Down opens it as it always has.");
        Assert.IsFalse(ClosedPick.Opens(Key.Down, ModifierKeys.Control, open: false, editable: false));
        Assert.IsFalse(ClosedPick.Opens(Key.Tab, ModifierKeys.None, open: false, editable: false));
        Assert.IsFalse(ClosedPick.Opens(Key.Enter, ModifierKeys.None, open: false, editable: false));
        Assert.IsFalse(ClosedPick.Opens(Key.Down, ModifierKeys.None, open: true, editable: false), "Open, Down moves through the list.");
        Assert.IsFalse(ClosedPick.Opens(Key.Down, ModifierKeys.None, open: false, editable: true));
    }

    [TestMethod]
    public void A_letter_typed_on_a_closed_box_opens_its_list_which_takes_the_letter_itself()
    {
        Assert.IsTrue(ClosedPick.OpensOn("S", open: false, editable: false));
        Assert.IsFalse(ClosedPick.OpensOn("S", open: true, editable: false), "Open, the list takes the letter itself.");
        Assert.IsFalse(ClosedPick.OpensOn("S", open: false, editable: true));
        Assert.IsFalse(ClosedPick.OpensOn("\t", open: false, editable: false));
        Assert.IsFalse(ClosedPick.OpensOn(string.Empty, open: false, editable: false));
        Assert.IsFalse(ClosedPick.OpensOn(null, open: false, editable: false));
    }

    // The keys as WPF sends them, to a box with no template and no window, so no list is drawn. A
    // box out of a window keeps its list shut until it is loaded into one, so what is seen here is
    // that a key or letter that would open it went no further and the value stayed.
    [TestMethod]
    public void Turned_on_it_hears_the_keys_sent_to_the_box_and_turned_off_it_does_not() => UiThreadHost.Run(() =>
    {
        ComboBox box = Box();
        ClosedPick.SetOpensList(box, true);
        Assert.IsTrue(ClosedPick.GetOpensList(box));

        Assert.AreEqual((true, "SOC"), (Pressed(box, Key.Down).Handled, box.SelectedItem));
        Assert.IsFalse(Pressed(box, Key.Tab).Handled, "Tab is the box's own.");
        Assert.AreEqual((true, "SOC"), (Typed(box, "O").Handled, box.SelectedItem), "A letter opens the list, which is given it once open.");

        ClosedPick.SetOpensList(box, false);
        Assert.IsFalse(ClosedPick.GetOpensList(box));
        Assert.IsFalse(Pressed(box, Key.Down).Handled);

        _ = Assert.ThrowsExactly<ArgumentNullException>(() => ClosedPick.GetOpensList(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => ClosedPick.SetOpensList(null!, true));
    });

    // A closed box of three projects, on the second, with no template and so no list to draw.
    private static ComboBox Box() =>
        new() { Template = new ControlTemplate(typeof(ComboBox)), ItemsSource = new[] { "OPS", "SOC", "SEC" }, SelectedIndex = 1 };

    private static KeyEventArgs Pressed(ComboBox box, Key key)
    {
        KeyEventArgs pressed = new(Keyboard.PrimaryDevice, new NoWindow(), 0, key) { RoutedEvent = UIElement.PreviewKeyDownEvent };
        box.RaiseEvent(pressed);
        return pressed;
    }

    private static TextCompositionEventArgs Typed(ComboBox box, string text)
    {
        TextCompositionEventArgs typed = new(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, box, text)) { RoutedEvent = UIElement.PreviewTextInputEvent };
        box.RaiseEvent(typed);
        return typed;
    }

    // Where a key comes from, as WPF asks of one: here, no window at all.
    private sealed class NoWindow : PresentationSource
    {
        public override Visual? RootVisual { get; set; }

        public override bool IsDisposed => false;

        protected override CompositionTarget? GetCompositionTargetCore() => null;
    }
}
