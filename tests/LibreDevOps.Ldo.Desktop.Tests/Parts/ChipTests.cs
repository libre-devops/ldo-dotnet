using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using LibreDevOps.Ldo.Desktop.Parts;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Parts;

[TestClass]
public sealed class ChipTests
{
    // The fault this control is for: a ToggleButton unchecks itself on a press, so the chip chosen
    // already looked unchosen while the choice still stood.
    [TestMethod]
    public void Pressing_the_chip_already_chosen_runs_its_command_and_leaves_it_chosen() => UiThreadHost.Run(() =>
    {
        Choice choice = new() { IsChosen = true };
        Chip chip = Bound(choice, _ => { });

        Press(chip);

        Assert.AreEqual((true, 1), (chip.IsChecked, choice.Presses));
    });

    [TestMethod]
    public void A_press_never_changes_the_look_by_itself_the_view_model_does() => UiThreadHost.Run(() =>
    {
        Choice choice = new();
        Chip ignored = Bound(choice, _ => { });
        Press(ignored);
        Assert.AreEqual((false, 1), (ignored.IsChecked, choice.Presses));

        Chip taken = Bound(choice, chosen => chosen.IsChosen = true);
        Press(taken);
        Assert.AreEqual((true, true), (taken.IsChecked, ignored.IsChecked));

        // A chip that turns something on and off by its command follows the value both ways.
        Chip flips = Bound(choice, chosen => chosen.IsChosen = !chosen.IsChosen);
        Press(flips);
        Assert.IsFalse(flips.IsChecked);
        Press(flips);
        Assert.IsTrue(flips.IsChecked);
    });

    // A screen reader's Toggle goes to OnToggle and never to the click: on a plain ToggleButton it
    // changed the look and ran nothing.
    [TestMethod]
    public void A_screen_readers_toggle_is_a_press() => UiThreadHost.Run(() =>
    {
        Choice choice = new();
        Chip chip = Bound(choice, chosen => chosen.IsChosen = true);
        IToggleProvider toggle = (IToggleProvider)new ToggleButtonAutomationPeer(chip).GetPattern(PatternInterface.Toggle);

        toggle.Toggle();
        Assert.AreEqual((true, 1, System.Windows.Automation.ToggleState.On), (chip.IsChecked, choice.Presses, toggle.ToggleState));

        toggle.Toggle();
        Assert.AreEqual((true, 2), (chip.IsChecked, choice.Presses));
    });

    private static Chip Bound(Choice choice, Action<Choice> onPress)
    {
        Chip chip = new() { Command = new Pressed(choice, onPress) };
        _ = chip.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(Choice.IsChosen)) { Source = choice, Mode = BindingMode.OneWay });
        return chip;
    }

    // As the mouse or the space bar presses it.
    private static void Press(ButtonBase button) =>
        typeof(ButtonBase).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, null);

    private sealed class Choice : System.ComponentModel.INotifyPropertyChanged
    {
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public int Presses { get; set; }

        public bool IsChosen
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(IsChosen)));
            }
        }
    }

    private sealed class Pressed(Choice choice, Action<Choice> onPress) : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            choice.Presses++;
            onPress(choice);
        }
    }
}
