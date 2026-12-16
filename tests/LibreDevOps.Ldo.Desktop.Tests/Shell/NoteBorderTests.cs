using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using LibreDevOps.Ldo.Desktop.Shell;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Shell;

[TestClass]
public sealed class NoteBorderTests
{
    // A plain border has no peer, which is why a note's frame is a NoteBorder: asking for a plain
    // one's peer to read a note out gave nothing, and the app stopped as the first note showed.
    [TestMethod]
    public void A_notes_frame_can_be_read_out_where_a_plain_border_cannot() => UiThreadHost.Run(() =>
    {
        NoteBorder note = new();
        AutomationProperties.SetName(note, "A made-up note.");
        AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite);

        AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(note);

        Assert.IsNull(UIElementAutomationPeer.CreatePeerForElement(new Border()));
        Assert.IsNotNull(peer);
        Assert.AreEqual(("A made-up note.", AutomationLiveSetting.Polite), (peer.GetName(), peer.GetLiveSetting()));
        peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    });
}
