using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Parts;

/// <summary>
/// A slider a screen reader meets as one control: its name, its value and what that means, which
/// the arrow keys change a step at a time. A plain Slider also shows UI Automation the two halves
/// of its track, which are buttons with no names, so a screen reader read out two unnamed buttons
/// beside it.
/// </summary>
public sealed class Stepper : Slider
{
    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new StepperPeer(this);

    // The slider's own peer, with the parts of its template left out.
    private sealed class StepperPeer(Stepper owner) : SliderAutomationPeer(owner)
    {
        protected override List<AutomationPeer>? GetChildrenCore() => null;
    }
}
