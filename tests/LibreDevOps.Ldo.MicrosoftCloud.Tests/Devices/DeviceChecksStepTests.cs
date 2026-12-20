using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Devices;

[TestClass]
public sealed class DeviceChecksStepTests : IDisposable
{
    private static readonly HuntInput Devices = new("alerts_Device", "alerts", "Device", "Alerts");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DeviceChecksStepTests()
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
    public void The_plan_names_the_devices_where_they_come_from_and_the_checks()
    {
        DeviceChecksStep step = Step(null, ["lt-con-0142", "{device}"], [Devices]);

        Assert.AreEqual(
            "devices: lt-con-0142, device, entered at Run|uses: alerts_Device: Device column from Alerts|checks: In Entra, Onboarded, Active, In Intune, Compliant, Antivirus up to date",
            string.Join('|', step.Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.AreEqual((StepKind.Query, false), (step.Kind, step.Changes));
        Assert.AreEqual("compliant entra", string.Join(' ', Step(["compliant", "entra"], [], []).Checks.Reverse()));
        Assert.AreEqual("checks: In Entra, Compliant", string.Join('|', Step(["compliant", "entra"], [], []).Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
    }

    [TestMethod]
    public void A_check_it_does_not_know_is_a_mistake() =>
        Assert.ThrowsExactly<ArgumentException>(() => Step(["entra", "tag"], ["web01"], []));

    [TestMethod]
    public void The_expectations_ask_for_the_checks_given_and_nothing_else()
    {
        DeviceExpectations expected = DeviceChecksStep.Expecting(["active", "antivirus"]);

        Assert.AreEqual((false, false, true, false, false, true), (expected.InEntra, expected.Onboarded, expected.Active, expected.InIntune, expected.Compliant, expected.AntivirusUpToDate));
        Assert.AreEqual("Onboarded, In Intune", string.Join(", ", DeviceChecksStep.Labels(["intune", "defender"])));
    }

    [TestMethod]
    public async Task Each_failed_check_is_a_row_and_any_failure_is_a_warning()
    {
        DeviceChecksStep step = Step(null, ["lt-con-0142", "{device}"], [Devices], Given("device", "lt-con-0087.contoso.example"));

        StepOutcome outcome = await step.RunAsync(Earlier("lt-con-0200", "LT-CON-0142", "not a device!"), CancellationToken.None);

        Assert.AreEqual(("Devices that passed all checks: 1 of 3.", true, false), (outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Incomplete));
        Assert.AreEqual("Device Check Result Detail", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "lt-con-0087.contoso.example|Compliant|Failed|noncompliant;"
                + "lt-con-0087.contoso.example|Antivirus up to date|Failed|out of date, 1.419.402.0;"
                + "lt-con-0200|Onboarded|Failed|not in Defender;"
                + "lt-con-0200|Active|Failed|not in Defender;"
                + "lt-con-0200|Antivirus up to date|Failed|no data in Advanced Hunting",
            string.Join(';', outcome.Table.Rows.Select(row => string.Join('|', row))));
        Assert.AreEqual(
            "input: device: lt-con-0087.contoso.example|input: alerts_Device: 3 values from Alerts|skipped: 1 value from earlier steps isn't a device name.",
            string.Join('|', outcome.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.IsTrue(new StepCondition("devices", StepTest.FoundSome).MetBy(outcome));
    }

    [TestMethod]
    public async Task Devices_that_pass_every_check_found_none_and_are_not_a_warning()
    {
        StepOutcome outcome = await Step(["entra", "defender"], ["lt-con-0142"], []).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("Devices that passed all checks: 1 of 1.", false), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.IsTrue(new StepCondition("devices", StepTest.FoundNone).MetBy(outcome));
        Assert.IsFalse(network.Asked.Any(asked => asked.Contains("runHuntingQuery", StringComparison.Ordinal) || asked.Contains("managedDevices", StringComparison.Ordinal)), "A service no check needs is not asked.");
    }

    [TestMethod]
    public async Task A_service_that_refuses_leaves_the_other_checks_standing()
    {
        network.DeviceRecords.RefusesIntune = true;

        StepOutcome outcome = await Step(null, ["lt-con-0142", "lt-con-0200"], []).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(
            ("Devices that passed all checks: 1 of 2. Couldn't check: In Intune, Compliant.", true, true),
            (outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Incomplete));
        StepFact refused = outcome.Facts.Single();
        Assert.AreEqual("read failed", refused.Label.ToString());
        StringAssert.StartsWith(refused.Value, "In Intune, Compliant: ", StringComparison.Ordinal);
        StringAssert.EndsWith(refused.Value, CloudTexts.IntuneHintScopeApp.Format(), StringComparison.Ordinal);
        Assert.AreEqual("Onboarded Active Antivirus up to date", string.Join(' ', outcome.Table!.Rows.Select(row => row[1])));
        Assert.IsFalse(new StepCondition("devices", StepTest.FoundNone).MetBy(outcome));
    }

    [TestMethod]
    public async Task A_check_that_fails_on_one_device_is_said_and_the_read_is_incomplete()
    {
        ProfileSession session = sessions.For(DemoTenant.Profile);
        DeviceChecker checker = new(session.EntraDevices, session.EntraGroups, session.Machines, session.ManagedDevices, new AntivirusReader(new FailingHunts()));
        DeviceChecksStep step = new("devices", Words("Devices"), Words("Check devices."), [], checker, ["defender", "antivirus"], ["lt-con-0142"]);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("Devices that passed all checks: 0 of 1. Couldn't check: Antivirus up to date.", true), (outcome.Summary.ToString(), outcome.Incomplete));
        Assert.AreEqual("lt-con-0142|Antivirus up to date|Couldn't check", string.Join('|', outcome.Table!.Rows.Single().Take(3)));
    }

    [TestMethod]
    public async Task Nothing_to_check_is_not_needed_and_asks_nothing()
    {
        DeviceChecksStep step = Step(null, ["{device}"], [Devices], Given("device", string.Empty, optional: true));

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("No devices to check.", true), (outcome.Summary.ToString(), outcome.NotNeeded));
        Assert.AreEqual("device: empty (no value entered)|alerts_Device: empty list (Alerts didn't run)", string.Join('|', outcome.Facts.Select(fact => fact.Value)));
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task A_device_the_runbook_names_is_checked_as_a_device_name_before_anything_is_sent()
    {
        InputException error = await Assert.ThrowsExactlyAsync<InputException>(() => Step(null, ["web01; drop"], []).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(CloudTexts.MachineNameBad.Id, error.What.Code);
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task More_devices_than_one_check_takes_are_cut_to_the_first_and_the_read_is_incomplete()
    {
        string[] many = [.. Enumerable.Range(0, MachineNames.Most + 1).Select(at => $"pc{at}")];

        StepOutcome outcome = await Step(["entra"], [], [Devices]).RunAsync(Earlier(many), CancellationToken.None);

        Assert.AreEqual(($"Devices that passed all checks: 0 of {MachineNames.Most}.", true, true), (outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Incomplete));
        Assert.AreEqual($"Checked the first {MachineNames.Most} of {MachineNames.Most + 1}.", outcome.Facts.Single(fact => fact.Label.Code == CloudTexts.DeviceChecksStepDevices.Id).Value);
        Assert.HasCount(MachineNames.Most, outcome.Table!.Rows);
    }

    private DeviceChecksStep Step(IReadOnlyList<string>? checks, IReadOnlyList<string> devices, IReadOnlyList<HuntInput> uses, RunInputs? inputs = null) =>
        new("devices", Words("Devices"), Words("Check devices."), [], sessions.For(DemoTenant.Profile).DeviceChecks, checks, devices, uses, inputs);

    private static RunInputs Given(string name, string value, bool optional = false)
    {
        RunInputs inputs = new([new RunInput(name, RunInputKind.Device, optional)]);
        inputs.Give(new Dictionary<string, string> { [name] = value });
        return inputs;
    }

    private static Dictionary<string, StepOutcome> Earlier(params string[] devices) =>
        new() { ["alerts"] = new StepOutcome(Words("Alerts."), [], new StepTable(["Device"], [.. devices.Select(device => (IReadOnlyList<string>)[device])])) };

    private static Phrase Words(string text) => CoreTexts.Written.With(new TextValue("text", text));

    private sealed class FailingHunts : IHuntRunner
    {
        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken) =>
            Task.FromException<HuntResult>(new ApiException(CloudTexts.HuntingEmpty.With()) { Api = "Microsoft Graph", Status = 400 });
    }
}
