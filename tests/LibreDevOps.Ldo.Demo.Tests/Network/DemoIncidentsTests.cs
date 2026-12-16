using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoIncidentsTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoIncidentsTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    private IncidentReader Reader => sessions.For(DemoTenant.Profile).Incidents;

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task The_queue_honours_the_window_the_status_and_the_severity_the_reader_asks_for()
    {
        DateTimeOffset week = clock.GetUtcNow().AddDays(-7);

        IReadOnlyList<Incident> all = await Reader.ListAsync(new IncidentQuery(week, OpenOnly: false, []), CancellationToken.None);
        IReadOnlyList<Incident> open = await Reader.ListAsync(new IncidentQuery(week, OpenOnly: true, []), CancellationToken.None);
        IReadOnlyList<Incident> high = await Reader.ListAsync(new IncidentQuery(clock.GetUtcNow().AddDays(-1), OpenOnly: true, ["high"]), CancellationToken.None);
        IReadOnlyList<Incident> changed = await Reader.ListAsync(new IncidentQuery(clock.GetUtcNow().AddHours(-1), OpenOnly: false, [], ByUpdated: true), CancellationToken.None);

        Assert.AreEqual("4127 4126 4124 4121 4118 4112 4109 4101", string.Join(' ', network.Incidents.Ids));
        Assert.AreEqual((8, 6, "4127 4126", "4127 4124"), (all.Count, open.Count, string.Join(' ', high.Select(incident => incident.Id)), string.Join(' ', changed.Select(incident => incident.Id))));
        Assert.AreEqual("Sentinel", high[1].SourceNames.Single());
    }

    [TestMethod]
    public async Task One_incident_is_read_whole_and_one_not_there_is_not_found()
    {
        Incident one = await Reader.ReadAsync("4124", CancellationToken.None);

        Assert.AreEqual(("Suspicious inbox forwarding rule", "BEC", "riley.chen@contoso.example"), (one.Title, one.CustomTags.Single(), one.Users.Single()));
        await Assert.ThrowsExactlyAsync<NotFoundException>(() => Reader.ReadAsync("1", CancellationToken.None));
    }

    [TestMethod]
    public async Task A_filter_the_app_never_writes_is_refused_as_graph_refuses_one_it_cannot_read()
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "https://graph.microsoft.com/v1.0/security/incidents?$filter=assignedTo%20eq%20'x'");

        using HttpResponseMessage answer = await network.GetInvoker().SendAsync(request, CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains("Invalid filter clause", await answer.Content.ReadAsStringAsync(CancellationToken.None));
    }
}
