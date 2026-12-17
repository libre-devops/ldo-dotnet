using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class ProbeTransportTests
{
    [TestMethod]
    public void It_makes_its_sender_once_and_none_once_closed()
    {
        using ProbeTransport transport = new();
        HttpMessageInvoker first = transport.GetInvoker();

        Assert.AreSame(first, transport.GetInvoker());
        Assert.IsNull(transport.Witness.IssuerRefused("graph.microsoft.com"));
        transport.Dispose();
        transport.Dispose();
        Assert.ThrowsExactly<ObjectDisposedException>(transport.GetInvoker);
    }
}
