using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo.Network;

namespace LibreDevOps.Ldo.App.Tests.Pim;

/// <summary>Refuses the reads of role policies while told to, as a sign-in without the policy permission is; the rest goes to the made-up tenant.</summary>
internal sealed class PoliciesRefused(DemoNetwork demo) : ITransportSource, IDisposable
{
    private readonly HttpMessageInvoker invoker = new(new Handler(demo, () => false));

    public bool Refusing { get; set; }

    public HttpMessageInvoker GetInvoker() => Refusing ? refusing.Value : invoker;

    private readonly Lazy<HttpMessageInvoker> refusing = new(() => new HttpMessageInvoker(new Handler(demo, () => true)));

    public void Dispose()
    {
        invoker.Dispose();
        if (refusing.IsValueCreated)
        {
            refusing.Value.Dispose();
        }
    }

    private sealed class Handler(DemoNetwork demo, Func<bool> refuse) : HttpMessageHandler
    {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            refuse() && request.RequestUri?.AbsolutePath.Contains("roleManagementPolicyAssignments", StringComparison.OrdinalIgnoreCase) == true
                ? Task.FromResult(Refused(request))
                : demo.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

        private static HttpResponseMessage Refused(HttpRequestMessage request) => new(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("""{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges to complete the operation."}}""", Encoding.UTF8, "application/json"),
            RequestMessage = request,
        };
    }
}
