using System.Windows.Input;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests;

[TestClass]
public sealed class MainWindowTests
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 1, 12, 9, 0, 0, TimeSpan.Zero));

    // As the window opens nothing inside it has the keyboard, and a key goes to the window alone:
    // a shortcut kept anywhere lower did nothing until something inside was clicked.
    [TestMethod]
    public void The_shortcuts_are_the_windows_own_so_they_work_before_anything_inside_has_the_keyboard() => UiThreadHost.Run(() =>
    {
        using AppHost host = new(_ => Composition.Demo(clock, TimeSpan.Zero));
        MainWindow window = new(host.Shell);

        // A key binding's command is bound through the window, once the dispatcher has run.
        UiThreadHost.Settle();
        List<KeyBinding> keys = [.. window.InputBindings.OfType<KeyBinding>()];

        Assert.AreEqual(
            "Control+K Control+P Control+OemPlus Control+Add Control+OemMinus Control+Subtract Control+D0 Control+NumPad0",
            string.Join(' ', keys.Select(key => $"{key.Modifiers}+{key.Key}")));

        KeyBinding palette = keys[0];
        Assert.IsTrue(palette.Command.CanExecute(null));
        palette.Command.Execute(null);
        Assert.IsTrue(host.Shell.Palette.IsOpen);

        double before = host.Shell.Zoom.Level;
        keys[2].Command.Execute(null);
        Assert.IsGreaterThan(before, host.Shell.Zoom.Level);
    });
}
