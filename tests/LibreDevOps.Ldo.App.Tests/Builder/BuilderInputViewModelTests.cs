using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderInputViewModelTests
{
    [TestMethod]
    public void Its_line_names_it_and_its_kind_and_its_remove_button_names_it_too()
    {
        BuilderInputViewModel ip = new(new RunInput("ip", RunInputKind.Ip, Optional: true));
        BuilderInputViewModel device = new(new RunInput("device", RunInputKind.Device));

        Assert.AreEqual(("ip: IP address, optional", "device: Device"), (ip.Text, device.ToString()));
        Assert.AreEqual("Remove ip: IP address, optional", ip.RemoveName);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new BuilderInputViewModel(null!));
    }
}
