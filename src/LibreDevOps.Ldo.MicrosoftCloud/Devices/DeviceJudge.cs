using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Devices;

// Judging the checks. Every check has the same shape: the lookup failed (error), it found nothing
// (unmet, and why), or it found a record, which a judge meets or not with a detail.
internal static class DeviceJudge
{
    public static List<CheckOutcome> Outcomes(DeviceExpectations expectations, Lookups found, Dictionary<string, IReadOnlySet<string>> members)
    {
        List<CheckOutcome> outcomes = [];
        (Found<IReadOnlyList<EntraDevice>> inEntra, Found<MachineLookup> inDefender, Found<IReadOnlyList<ManagedDevice>> inIntune, Found<AntivirusStatus> antivirus) = found;
        IReadOnlyList<EntraDevice>? devices = inEntra.Value is { Count: > 0 } some ? some : null;
        if (expectations.InEntra)
        {
            outcomes.Add(Entra(inEntra));
        }

        Machine? machine = inDefender.Value?.Newest;
        string noDefender = CloudTexts.DeviceCheckNoDefender.Format();
        if (expectations.Onboarded)
        {
            outcomes.Add(Judge("defender", inDefender.Error, machine, noDefender, Onboarded));
        }

        if (expectations.Active)
        {
            outcomes.Add(Judge("active", inDefender.Error, machine, noDefender, Active));
        }

        outcomes.AddRange(expectations.Tags.Select(tag => Judge($"tag {tag}", inDefender.Error, machine, noDefender, found => Tagged(found, tag))));
        outcomes.AddRange(expectations.DeviceGroups.Select(group => Judge($"device group {group}", inDefender.Error, machine, noDefender, found => InDeviceGroup(found, group))));
        string noEntra = CloudTexts.DeviceCheckNoEntra.Format();
        outcomes.AddRange(expectations.Groups.Select(group => Judge($"group {group}", inEntra.Error, devices, noEntra, found => Member(found, members.GetValueOrDefault(group)))));
        ManagedDevice? newest = inIntune.Value is { Count: > 0 } managed ? managed[0] : null;
        string noIntune = CloudTexts.DeviceCheckNoIntune.Format();
        if (expectations.InIntune)
        {
            outcomes.Add(Judge("intune", inIntune.Error, newest, noIntune, found => (true, found.ManagementAgent.Length > 0 ? found.ManagementAgent : CloudTexts.DeviceCheckEnrolled.Format())));
        }

        if (expectations.Compliant)
        {
            outcomes.Add(Judge("compliant", inIntune.Error, newest, noIntune, found => (found.IsCompliant, found.IsCompliant ? CloudTexts.DeviceCheckIsCompliant.Format() : Or(found.Compliance))));
        }

        outcomes.AddRange(Antivirus(expectations, antivirus));
        return outcomes;
    }

    // Defender's own check that the signatures are current, and the oldest version allowed. A
    // check that does not apply to the device, or has not run, is not held against it.
    private static List<CheckOutcome> Antivirus(DeviceExpectations expectations, Found<AntivirusStatus> antivirus)
    {
        List<CheckOutcome> outcomes = [];
        AntivirusStatus? reported = antivirus.Value is { Found: true } status ? status : null;
        string missing = CloudTexts.DeviceCheckNoAntivirus.Format();
        if (expectations.AntivirusUpToDate)
        {
            outcomes.Add(Judge("antivirus", antivirus.Error, reported, missing, UpToDate));
        }

        if (expectations.SignatureAtLeast is { Length: > 0 } minimum)
        {
            outcomes.Add(Judge($"signature at least {minimum}", antivirus.Error, reported, missing, found => found.OlderThan(minimum)
                ? (false, found.Signature.Length > 0 ? found.Signature : CloudTexts.DeviceCheckAvUnknown.Format())
                : (true, found.Signature)));
        }

        return outcomes;
    }

    private static (bool, string) UpToDate(AntivirusStatus status)
    {
        TextValue signature = new("signature", Or(status.Signature));
        return status.UpToDate switch
        {
            true => (true, CloudTexts.DeviceCheckAvUpToDate.Format(signature)),
            false => (false, CloudTexts.DeviceCheckAvOutOfDate.Format(signature)),
            null => (true, CloudTexts.DeviceCheckAvNotAssessed.Format(signature)),
        };
    }

    private static CheckOutcome Entra(Found<IReadOnlyList<EntraDevice>> inEntra)
    {
        if (inEntra.Error is { } error)
        {
            return new CheckOutcome("entra", CheckStatus.Error, error);
        }

        IReadOnlyList<EntraDevice> devices = inEntra.Value ?? [];
        if (devices.Count == 0)
        {
            return new CheckOutcome("entra", CheckStatus.Unmet, CloudTexts.DeviceCheckNoEntra.Format());
        }

        if (devices.All(device => device.Enabled is false))
        {
            return new CheckOutcome("entra", CheckStatus.Unmet, CloudTexts.DeviceCheckDisabled.Format());
        }

        return new CheckOutcome("entra", CheckStatus.Met, devices.Count == 1
            ? CloudTexts.DeviceCheckPresent.Format()
            : CloudTexts.DeviceCheckShared.Format(new TextValue("count", devices.Count)));
    }

    private static CheckOutcome Judge<T>(string check, string? error, T? found, string missing, Func<T, (bool Met, string Detail)> judge)
        where T : class
    {
        if (error is not null)
        {
            return new CheckOutcome(check, CheckStatus.Error, error);
        }

        if (found is null)
        {
            return new CheckOutcome(check, CheckStatus.Unmet, missing);
        }

        (bool met, string detail) = judge(found);
        return new CheckOutcome(check, met ? CheckStatus.Met : CheckStatus.Unmet, detail);
    }

    private static (bool, string) Onboarded(Machine machine) =>
        string.Equals(machine.Onboarding, "Onboarded", StringComparison.OrdinalIgnoreCase)
            ? (true, CloudTexts.DeviceCheckIsOnboarded.Format(new TextValue("health", Or(machine.Health))))
            : (false, machine.Onboarding.Length > 0 ? machine.Onboarding : CloudTexts.DeviceCheckNotOnboarded.Format());

    private static (bool, string) Active(Machine machine) =>
        (string.Equals(machine.Health, "Active", StringComparison.OrdinalIgnoreCase), Or(machine.Health));

    private static (bool, string) Tagged(Machine machine, string tag)
    {
        bool tagged = machine.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase);
        return (tagged, tagged ? CloudTexts.DeviceCheckTagged.Format() : CloudTexts.DeviceCheckUntagged.Format());
    }

    private static (bool, string) InDeviceGroup(Machine machine, string group) =>
        string.Equals(machine.DeviceGroup, group, StringComparison.OrdinalIgnoreCase)
            ? (true, CloudTexts.DeviceCheckInDeviceGroup.Format())
            : (false, CloudTexts.DeviceCheckInOther.Format(new TextValue("group", Or(machine.DeviceGroup))));

    // A member when any of the Entra objects with the name is in the group.
    private static (bool, string) Member(IReadOnlyList<EntraDevice> devices, IReadOnlySet<string>? members)
    {
        bool member = members is not null && devices.Any(device => members.Contains(device.Id));
        return (member, member ? CloudTexts.DeviceCheckMember.Format() : CloudTexts.DeviceCheckNotMember.Format());
    }

    private static string Or(string value) => value.Length > 0 ? value : "-";
}
