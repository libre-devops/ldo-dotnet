using System.Net;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class DevicesStepTests : IDisposable
{
    private const string Nothing = """{"error": {"code": "ResourceNotFound", "message": "No recent machines."}}""";

    private const string Two = """
        {"value": [
          {"id": "0123456789abcdef0123456789abcdef01234567", "computerDnsName": "b.corp.example", "healthStatus": "Inactive", "lastSeen": "2026-11-01T00:00:00Z", "osPlatform": "Windows11", "version": "24H2", "rbacGroupName": "Laptops"},
          {"id": "1123456789abcdef0123456789abcdef01234567", "computerDnsName": "a.corp.example", "healthStatus": "Inactive", "lastSeen": "2026-09-01T00:00:00Z", "osPlatform": "Linux", "version": ""}]}
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly MachineReader reader;

    public DevicesStepTests() =>
        reader = new MachineReader(new ApiClient(DefenderApi.Options(DefenderApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public", clock);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_lists_the_devices_not_seen_for_its_days_the_one_silent_longest_first()
    {
        network.Answer(HttpStatusCode.OK, Two);
        DevicesStep step = Step(30, HuntExpect.Anything);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.Contains("lastSeen lt 2026-11-16T09:30:00Z", Uri.UnescapeDataString(network.Sent.Single().Url.Query));
        Assert.AreEqual(("2 devices not seen for 30 days.", false), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Device Health LastSeen Os DeviceGroup Id", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("a.corp.example|Inactive|2026-09-01T00:00:00Z|Linux||1123456789abcdef0123456789abcdef01234567", string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("Windows11 24H2", outcome.Table.Rows[1][3]);
        Assert.IsEmpty(outcome.Table.Links, "The app has no proven address for a device's page, so its rows lead nowhere.");
        Assert.AreEqual("not seen for: 30 days or more", string.Join(' ', step.Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
    }

    [TestMethod]
    [DataRow(HuntExpect.NoRows, 2, "2 devices not seen for 7 days, expected none.", true)]
    [DataRow(HuntExpect.NoRows, 1, "1 device not seen for 7 days, expected none.", true)]
    [DataRow(HuntExpect.NoRows, 0, "All devices were seen in the last 7 days.", false)]
    [DataRow(HuntExpect.SomeRows, 0, "All devices seen in the last 7 days, expected at least one not seen.", true)]
    [DataRow(HuntExpect.SomeRows, 1, "1 device not seen for 7 days.", false)]
    public async Task What_it_finds_needs_a_look_when_it_is_not_what_was_expected(HuntExpect expect, int found, string said, bool look)
    {
        if (found == 0)
        {
            network.Answer(HttpStatusCode.NotFound, Nothing);
        }
        else
        {
            network.Answer(HttpStatusCode.OK, found == 2 ? Two : """{"value": [{"id": "x", "computerDnsName": "a", "lastSeen": "2026-09-01T00:00:00Z"}]}""");
        }

        StepOutcome outcome = await Step(7, expect).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((said, look), (outcome.Summary.ToString(), outcome.NeedsAttention));
    }

    [TestMethod]
    public void What_it_expects_is_in_its_plan()
    {
        Assert.AreEqual("none (warning if any found)", Step(30, HuntExpect.NoRows).Plan[1].Value);
        Assert.AreEqual("at least one (warning if none found)", Step(30, HuntExpect.SomeRows).Plan[1].Value);
    }

    private DevicesStep Step(int days, HuntExpect expect) =>
        new("quiet", new TextEntry("n", "Quiet").With(), new TextEntry("p", "Lists them.").With(), reader, [], days, expect);
}
