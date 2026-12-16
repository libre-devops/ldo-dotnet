using System.Net;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class HttpTransportTests
{
    [TestMethod]
    public void There_is_one_sender_made_the_first_time_it_is_asked_for()
    {
        using HttpTransport transport = new();

        Assert.AreSame(transport.GetInvoker(), transport.GetInvoker());
    }

    [TestMethod]
    public void Once_let_go_it_cannot_be_used()
    {
        HttpTransport transport = new();
        try
        {
            transport.GetInvoker();
        }
        finally
        {
            transport.Dispose();
        }

        Assert.ThrowsExactly<ObjectDisposedException>(transport.GetInvoker);
    }

    [TestMethod]
    public void The_handler_follows_no_redirect_keeps_no_cookie_and_sends_no_trace_header()
    {
        using SocketsHttpHandler handler = HttpTransport.CreateHandler();

        Assert.IsFalse(handler.AllowAutoRedirect);
        Assert.IsFalse(handler.UseCookies);
        Assert.IsNull(handler.ActivityHeadersPropagator);
        Assert.AreEqual(DecompressionMethods.All, handler.AutomaticDecompression);
        Assert.AreEqual(TimeSpan.FromSeconds(10), handler.ConnectTimeout);
    }
}
