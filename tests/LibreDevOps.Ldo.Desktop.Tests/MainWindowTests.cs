using System.Windows.Input;
using System.Windows.Media.Imaging;
using LibreDevOps.Ldo.App.Builder;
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

    // Without one of its own, the title bar and the taskbar showed .NET's.
    [TestMethod]
    public void The_window_has_the_apps_own_icon_drawn_for_every_size_windows_asks_for() => UiThreadHost.Run(() =>
    {
        using AppHost host = new(_ => Composition.Demo(clock, TimeSpan.Zero));
        MainWindow window = new(host.Shell);

        BitmapFrame icon = (BitmapFrame)window.Icon;
        List<int> sizes = [.. icon.Decoder.Frames.Select(frame => frame.PixelWidth).Order()];

        CollectionAssert.AreEqual(Sizes, sizes);
    });

    // Closing with a runbook not saved: the window stays open on the builder, which asks Save,
    // Don't save or Cancel, and closes the window itself once the changes are let go. Windows
    // ending the session asks the window the same question through MayClose.
    [TestMethod]
    public void Closing_with_a_runbook_not_saved_shows_the_builder_asking_and_closes_once_the_changes_are_let_go() => UiThreadHost.Run(() =>
    {
        using AppHost host = new(_ => Composition.Demo(clock, TimeSpan.Zero));
        MainWindow window = new(host.Shell);
        BuilderPageViewModel builder = host.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        int closing = 0;
        int closed = 0;
        window.Closing += (_, _) => closing++;
        window.Closed += (_, _) => closed++;
        Assert.IsTrue(window.MayClose(), "Nothing to lose.");

        builder.DraftName = "Half done";
        window.Close();

        Assert.AreEqual((1, 0), (closing, closed));
        Assert.AreSame(builder, host.Shell.CurrentPage);
        Assert.AreEqual("Save changes to Half done before closing?", builder.UnsavedText);

        builder.KeepEditingCommand.Execute(null);
        Assert.IsFalse(window.MayClose());
        builder.DiscardCommand.Execute(null);

        Assert.AreEqual((2, 1), (closing, closed));
    });

    private static readonly int[] Sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
}
