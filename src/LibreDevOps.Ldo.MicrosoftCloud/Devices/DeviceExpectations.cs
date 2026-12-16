using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Devices;

/// <summary>
/// What every device in a check should be, as <c>ldo devices check</c> takes it: each one asked
/// for is one check on each device.
/// </summary>
public sealed record DeviceExpectations
{
    /// <summary>Whether it should be in Entra ID, and enabled there.</summary>
    public bool InEntra { get; init; } = true;

    /// <summary>Whether it should be onboarded to Defender for Endpoint.</summary>
    public bool Onboarded { get; init; } = true;

    /// <summary>Whether Defender's health should be Active.</summary>
    public bool Active { get; init; }

    /// <summary>The Defender tags it should have.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>The Defender device group it should be in, by name: one of these.</summary>
    public IReadOnlyList<string> DeviceGroups { get; init; } = [];

    /// <summary>The Entra groups it should be in, by object id or name, nested membership counting.</summary>
    public IReadOnlyList<string> Groups { get; init; } = [];

    /// <summary>Whether it should be enrolled in Intune.</summary>
    public bool InIntune { get; init; }

    /// <summary>Whether Intune should rate it compliant.</summary>
    public bool Compliant { get; init; }

    /// <summary>Whether Defender should find its antivirus signatures current.</summary>
    public bool AntivirusUpToDate { get; init; }

    /// <summary>The oldest antivirus signature version it may have, such as 1.419.0.0, or empty for none.</summary>
    public string SignatureAtLeast { get; init; } = string.Empty;

    /// <summary>Whether a check needs Entra: being there, or a group.</summary>
    public bool NeedsEntra => InEntra || Groups.Count > 0;

    /// <summary>Whether a check needs Defender.</summary>
    public bool NeedsDefender => Onboarded || Active || Tags.Count > 0 || DeviceGroups.Count > 0;

    /// <summary>Whether a check needs Intune.</summary>
    public bool NeedsIntune => InIntune || Compliant;

    /// <summary>Whether a check needs its antivirus versions, from Advanced Hunting.</summary>
    public bool NeedsAntivirus => AntivirusUpToDate || SignatureAtLeast.Length > 0;

    /// <summary>The checks, in the order they are shown.</summary>
    public IReadOnlyList<DeviceCheck> Checks
    {
        get
        {
            List<DeviceCheck> checks = [];
            Add(checks, InEntra, "entra", CloudTexts.DeviceCheckEntra.With());
            Add(checks, Onboarded, "defender", CloudTexts.DeviceCheckOnboarded.With());
            Add(checks, Active, "active", CloudTexts.DeviceCheckActive.With());
            checks.AddRange(Tags.Select(tag => new DeviceCheck($"tag {tag}", CloudTexts.DeviceCheckTag.With(new TextValue("tag", tag)))));
            checks.AddRange(DeviceGroups.Select(group => new DeviceCheck($"device group {group}", CloudTexts.DeviceCheckDeviceGroup.With(new TextValue("group", group)))));
            checks.AddRange(Groups.Select(group => new DeviceCheck($"group {group}", CloudTexts.DeviceCheckGroup.With(new TextValue("group", group)))));
            Add(checks, InIntune, "intune", CloudTexts.DeviceCheckIntune.With());
            Add(checks, Compliant, "compliant", CloudTexts.DeviceCheckCompliant.With());
            Add(checks, AntivirusUpToDate, "antivirus", CloudTexts.DeviceCheckAntivirus.With());
            if (SignatureAtLeast.Length > 0)
            {
                checks.Add(new DeviceCheck($"signature at least {SignatureAtLeast}", CloudTexts.DeviceCheckSignature.With(new TextValue("version", SignatureAtLeast))));
            }

            return checks;
        }
    }

    /// <summary>Refuses expectations that check nothing, or whose signature version is not one.</summary>
    /// <exception cref="InputException">Nothing is asked for, or the version is not one.</exception>
    public void RequireSome()
    {
        if (SignatureAtLeast.Length > 0)
        {
            _ = AntivirusVersions.Require(SignatureAtLeast);
        }

        if (Checks.Count == 0)
        {
            throw new InputException(CloudTexts.DeviceCheckNothing.With(), CloudTexts.DeviceCheckNothingHint.With());
        }
    }

    private static void Add(List<DeviceCheck> checks, bool wanted, string key, Phrase label)
    {
        if (wanted)
        {
            checks.Add(new DeviceCheck(key, label));
        }
    }
}

/// <summary>One check made on every device.</summary>
/// <param name="Key">What it is called, as the CLI calls it: entra, defender, tag Finance.</param>
/// <param name="Label">What it is, in words.</param>
public sealed record DeviceCheck(string Key, Phrase Label);

/// <summary>How a check went.</summary>
public enum CheckStatus
{
    /// <summary>The device is as expected.</summary>
    Met,

    /// <summary>It is not.</summary>
    Unmet,

    /// <summary>It could not be read.</summary>
    Error,
}

/// <summary>One check on one device.</summary>
/// <param name="Check">The check's key.</param>
/// <param name="Status">How it went.</param>
/// <param name="Detail">What was found.</param>
public sealed record CheckOutcome(string Check, CheckStatus Status, string Detail);

/// <summary>Every check on one device.</summary>
/// <param name="Name">The device's name, as asked.</param>
/// <param name="Outcomes">Each check, in the order of the expectations' checks.</param>
public sealed record DeviceCheckReport(string Name, IReadOnlyList<CheckOutcome> Outcomes)
{
    /// <summary>Whether it met every check.</summary>
    public bool Complete => Outcomes.All(outcome => outcome.Status == CheckStatus.Met);

    /// <summary>The outcome of a check, or null when it was not asked.</summary>
    /// <param name="check">The check's key.</param>
    /// <returns>The outcome.</returns>
    public CheckOutcome? Outcome(string check) => Outcomes.FirstOrDefault(outcome => outcome.Check == check);
}
