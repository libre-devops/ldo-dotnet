using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Devices;

[TestClass]
public sealed class DeviceCheckerTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DeviceCheckerTests()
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
    public async Task Each_device_is_judged_on_every_check_across_the_three_services()
    {
        DeviceExpectations expected = new()
        {
            Active = true,
            Tags = ["finance"],
            Groups = ["Finance laptops"],
            InIntune = true,
            Compliant = true,
        };

        IReadOnlyList<DeviceCheckReport> reports = await Checker().CheckAsync(["lt-con-0142.contoso.example", "lt-con-0087.contoso.example", "lt-con-0200", "kiosk-07.contoso.example"], expected, CancellationToken.None);

        Assert.AreEqual("lt-con-0142.contoso.example lt-con-0087.contoso.example lt-con-0200 kiosk-07.contoso.example", string.Join(' ', reports.Select(report => report.Name)));
        Assert.AreEqual(
            "Met present|Met onboarded, Active|Met Active|Met tagged|Met member|Met mdm|Met compliant",
            Outcomes(reports[0]));
        Assert.AreEqual(
            "Met 2 objects share the name|Met onboarded, Active|Met Active|Unmet tag missing|Unmet not a member|Met mdm|Unmet noncompliant",
            Outcomes(reports[1]));
        Assert.AreEqual(
            "Met present|Unmet no Defender record|Unmet no Defender record|Unmet no Defender record|Unmet not a member|Met mdm|Met compliant",
            Outcomes(reports[2]));
        Assert.AreEqual("Unmet NoSensorData", $"{reports[3].Outcome("active")!.Status} {reports[3].Outcome("active")!.Detail}");
        Assert.AreEqual("True False False False", string.Join(' ', reports.Select(report => report.Complete)));
    }

    [TestMethod]
    public async Task A_group_is_read_once_for_the_whole_pass_not_once_a_device()
    {
        DeviceExpectations expected = new() { Onboarded = false, Groups = ["7b1d0c3e-1111-4a5b-8c6d-000000000001"] };

        IReadOnlyList<DeviceCheckReport> reports = await Checker().CheckAsync(["lt-con-0142", "lt-con-0087", "ws-con-0019"], expected, CancellationToken.None);

        Assert.AreEqual("True True True", string.Join(' ', reports.Select(report => report.Outcome("group 7b1d0c3e-1111-4a5b-8c6d-000000000001")!.Status == CheckStatus.Met)));
        Assert.HasCount(1, network.Asked.Where(asked => asked.Contains("/transitiveMembers", StringComparison.Ordinal)));
        Assert.IsFalse(network.Asked.Any(asked => asked.Contains("api.security", StringComparison.Ordinal) || asked.Contains("machines", StringComparison.Ordinal)), "Defender is not asked when no check needs it.");
    }

    [TestMethod]
    public async Task A_disabled_object_alone_is_not_in_entra_as_wanted()
    {
        IReadOnlyList<DeviceCheckReport> reports = await Checker().CheckAsync(["lt-con-0077", "web02"], new DeviceExpectations { Onboarded = false }, CancellationToken.None);

        Assert.AreEqual("Unmet disabled in Entra|Unmet not in Entra", string.Join('|', reports.Select(report => $"{report.Outcomes[0].Status} {report.Outcomes[0].Detail}")));
    }

    [TestMethod]
    public async Task A_refusal_ends_the_check_since_every_device_would_fail_alike()
    {
        network.DeviceRecords.RefusesIntune = true;

        await Assert.ThrowsExactlyAsync<ApiException>(() => Checker().CheckAsync(["lt-con-0142"], new DeviceExpectations { InIntune = true }, CancellationToken.None));
    }

    [TestMethod]
    public async Task Anything_else_that_fails_is_that_devices_error_on_the_checks_it_needs()
    {
        using FakeTransport failing = new();
        failing.Answer(HttpStatusCode.BadRequest, """{"error": {"code": "BadRequest", "message": "Something was wrong with the filter."}}""");
        ApiClient graph = new(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), failing, new FakeTokens(clock), clock);
        ProfileSession session = sessions.For(DemoTenant.Profile);
        DeviceChecker checker = new(new EntraDeviceReader(graph), new EntraGroupReader(graph), session.Machines, session.ManagedDevices, session.Antivirus);

        IReadOnlyList<DeviceCheckReport> reports = await checker.CheckAsync(["lt-con-0142"], new DeviceExpectations(), CancellationToken.None);

        CheckOutcome entra = reports[0].Outcome("entra")!;
        Assert.AreEqual(CheckStatus.Error, entra.Status);
        Assert.Contains("Something was wrong with the filter.", entra.Detail);
        Assert.AreEqual(CheckStatus.Met, reports[0].Outcome("defender")!.Status);
    }

    [TestMethod]
    public async Task Antivirus_is_judged_from_one_hunt_for_the_whole_pass()
    {
        DeviceExpectations expected = new() { InEntra = false, Onboarded = false, AntivirusUpToDate = true, SignatureAtLeast = "1.421.0.0" };

        IReadOnlyList<DeviceCheckReport> reports = await Checker().CheckAsync(["lt-con-0142", "lt-con-0087.contoso.example", "web01", "lt-con-0200"], expected, CancellationToken.None);

        Assert.AreEqual(
            "Met up to date, 1.421.1530.0|Met 1.421.1530.0 / Unmet out of date, 1.419.402.0|Unmet 1.419.402.0 / Met not assessed, 1.421.1520.0|Met 1.421.1520.0 / Unmet not in Advanced Hunting|Unmet not in Advanced Hunting",
            string.Join(" / ", reports.Select(Outcomes)));
        Assert.AreEqual("POST graph.microsoft.com/v1.0/security/runHuntingQuery", network.Asked.Single());
    }

    [TestMethod]
    public async Task A_hunt_that_fails_is_every_devices_error_and_one_refused_ends_the_check()
    {
        ProfileSession session = sessions.For(DemoTenant.Profile);
        FailingHunts hunts = new() { Failure = new ApiException(CloudTexts.HuntingEmpty.With()) { Api = "Microsoft Graph", Status = 400 } };
        DeviceChecker checker = new(session.EntraDevices, session.EntraGroups, session.Machines, session.ManagedDevices, new AntivirusReader(hunts));
        DeviceExpectations expected = new() { AntivirusUpToDate = true };

        IReadOnlyList<DeviceCheckReport> reports = await checker.CheckAsync(["lt-con-0142", "web01"], expected, CancellationToken.None);

        Assert.AreEqual("Error Error", string.Join(' ', reports.Select(report => report.Outcome("antivirus")!.Status)));
        Assert.AreEqual(CheckStatus.Met, reports[0].Outcome("defender")!.Status);
        hunts.Failure = new ApiException(CloudTexts.HuntingEmpty.With()) { Api = "Microsoft Graph", Status = 403 };
        await Assert.ThrowsExactlyAsync<ApiException>(() => checker.CheckAsync(["lt-con-0142"], expected, CancellationToken.None));
    }

    [TestMethod]
    public async Task Names_and_expectations_are_refused_before_anything_is_sent()
    {
        DeviceChecker checker = Checker();

        await Assert.ThrowsExactlyAsync<InputException>(() => checker.CheckAsync(["web01; drop"], new DeviceExpectations(), CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InputException>(() => checker.CheckAsync(["web01"], new DeviceExpectations { InEntra = false, Onboarded = false }, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InputException>(() => checker.CheckAsync([.. Enumerable.Range(0, MachineNames.Most + 1).Select(index => $"pc{index}")], new DeviceExpectations(), CancellationToken.None));
        Assert.IsEmpty(network.Asked);
    }

    private DeviceChecker Checker() => sessions.For(DemoTenant.Profile).DeviceChecks;

    private sealed class FailingHunts : IHuntRunner
    {
        public ApiException? Failure { get; set; }

        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken) =>
            Task.FromException<HuntResult>(Failure is null ? new InvalidOperationException("No failure set.") : Failure);
    }

    private static string Outcomes(DeviceCheckReport report) =>
        string.Join('|', report.Outcomes.Select(outcome => $"{outcome.Status} {outcome.Detail}"));
}
