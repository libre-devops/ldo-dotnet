using System.Net;
using System.Text;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(PimPages.Morning);
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public PimPageViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task Nothing_is_read_until_asked_then_every_area_is_read_with_the_real_reader()
    {
        PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        Assert.IsEmpty(page.Rows);

        await page.RefreshCommand.ExecuteAsync(null);

        Assert.HasCount(14, page.Rows);
        Assert.AreEqual("Entra Exchange Administrator Waiting", $"{page.Rows[0].AreaText} {page.Rows[0].Role} {page.Rows[0].State}");
        Assert.AreEqual("8 eligible", page.EligibleText);
        Assert.AreEqual("5 active", page.ActiveText);
        Assert.IsFalse(page.HasWarnings);
        Assert.IsFalse(page.IsLoading);
    }

    [TestMethod]
    [DataRow("reader", 5)]
    [DataRow("AZURE", 4)]
    [DataRow("Platform Admins", 2)]
    [DataRow("  ", 14)]
    [DataRow("nothing like it", 0)]
    public async Task The_filter_keeps_a_role_whose_name_area_or_scope_holds_the_text(string filter, int count)
    {
        PimPageViewModel page = await LoadedAsync();

        page.FilterText = filter;

        Assert.HasCount(count, page.Rows);
    }

    [TestMethod]
    public async Task A_rows_action_opens_a_request_for_it_and_a_row_without_one_opens_nothing()
    {
        PimPageViewModel page = await LoadedAsync();
        PimRoleRowViewModel assigned = page.Rows.First(row => row.State == PimRowState.Assigned);
        PimRoleRowViewModel active = page.Rows.First(row => row.State == PimRowState.Active);

        page.ActCommand.Execute(assigned);
        Assert.IsFalse(page.HasRequest);
        page.ActCommand.Execute(active);

        Assert.AreEqual(active, page.Request?.Row);
        Assert.IsFalse(page.Request?.IsActivation);
        page.CloseRequestCommand.Execute(null);
        Assert.IsFalse(page.HasRequest);
    }

    [TestMethod]
    public async Task A_request_in_flight_is_not_closed_or_replaced()
    {
        PimPageViewModel page = await LoadedAsync();
        page.ActCommand.Execute(page.Rows[1]);
        PimRequestViewModel request = page.Request!;

        request.Stage = RequestStage.Sending;
        page.CloseRequestCommand.Execute(null);
        page.ActCommand.Execute(page.Rows[2]);

        Assert.AreSame(request, page.Request);
        Assert.IsFalse(request.CanClose);
    }

    [TestMethod]
    public async Task An_area_that_cannot_be_read_says_why_and_the_others_are_shown()
    {
        using GraphRefused refused = new(network);
        using ProfileSessions limited = new(new EngineParts { Clock = clock, Transport = refused, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/test" });
        PimPageViewModel page = new(limited.For(DemoTenant.Profile), clock);

        await page.RefreshCommand.ExecuteAsync(null);

        Assert.IsTrue(page.HasWarnings);
        Assert.HasCount(2, page.Warnings);
        Assert.StartsWith("Entra could not be read: ", page.Warnings[0]);
        Assert.StartsWith("Groups could not be read: ", page.Warnings[1]);
        Assert.IsTrue(page.Rows.All(row => row.AreaText == "Azure"));
        Assert.HasCount(4, page.Rows);
    }

    private async Task<PimPageViewModel> LoadedAsync()
    {
        PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        await page.RefreshCommand.ExecuteAsync(null);
        return page;
    }

    // Graph refuses as it does a sign-in without the PIM permissions; Resource Manager answers as the made-up tenant does.
    private sealed class GraphRefused(DemoNetwork demo) : ITransportSource, IDisposable
    {
        private readonly HttpMessageInvoker invoker = new(new Handler(demo));

        public HttpMessageInvoker GetInvoker() => invoker;

        public void Dispose() => invoker.Dispose();

        private sealed class Handler(DemoNetwork demo) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                request.RequestUri?.Host == "graph.microsoft.com"
                    ? Task.FromResult(Refused(request))
                    : demo.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

            private static HttpResponseMessage Refused(HttpRequestMessage request) => new(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("""{"error":{"code":"UnknownError","message":"{\"errorCode\":\"PermissionScopeNotGranted\",\"message\":\"missing scope\"}"}}""", Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
