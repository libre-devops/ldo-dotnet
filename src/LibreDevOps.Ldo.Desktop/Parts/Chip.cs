using System.Windows.Controls.Primitives;

namespace LibreDevOps.Ldo.Desktop.Parts;

/// <summary>
/// A chip that runs a command and shows what its view model says: a press runs the command, and
/// the chip looks chosen only while the value it is bound to says so. A plain ToggleButton flips
/// its own look on every press before the command runs, so pressing the chip already chosen in a
/// row made it look unchosen, while the choice still stood.
/// </summary>
/// <remarks>
/// For a chip with a Command and a one-way IsChecked. A chip that shows or hides something by a
/// two-way IsChecked, with no command, stays a ToggleButton: flipping itself is what it is for.
/// </remarks>
public sealed class Chip : ToggleButton
{
    private bool pressing;

    /// <inheritdoc />
    protected override void OnClick()
    {
        pressing = true;
        try
        {
            base.OnClick();
        }
        finally
        {
            pressing = false;
        }
    }

    /// <inheritdoc />
    protected override void OnToggle()
    {
        // A press leaves the look to the view model. Asked to toggle in any other way (a screen
        // reader's Toggle comes straight here), the chip takes it as a press, so the command runs
        // then too and the look cannot part from what is chosen.
        if (!pressing)
        {
            OnClick();
        }
    }
}
