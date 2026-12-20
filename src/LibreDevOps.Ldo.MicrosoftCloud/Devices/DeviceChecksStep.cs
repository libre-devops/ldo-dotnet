using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Devices;

/// <summary>
/// A runbook step that checks named devices as the Device checks page does, changing nothing: in
/// Entra ID, onboarded to Defender and active there, enrolled in Intune and compliant, and with
/// antivirus up to date, or the checks it is given of these. Its devices are named in the runbook,
/// given at Run, or the values of earlier steps' columns, each checked as a device name before it is
/// looked up; one from an earlier step that is not is left out and counted. Each service is read on
/// its own, so one that refuses the sign-in (as Intune does the Azure CLI's) leaves the others' checks
/// standing: its checks are said not to have been made, and the read is incomplete. Its table has a
/// row for each check a device failed or couldn't be checked on; any failed check needs a look.
/// Nothing to check (an optional input left empty, and earlier steps that gave nothing) is not needed.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="dependsOn">The steps it waits for.</param>
/// <param name="checker">Checks the devices.</param>
/// <param name="checks">The checks it makes, by their keys (<see cref="CheckKeys" />); every one when null or empty.</param>
/// <param name="devices">The devices it names, each a device name or a placeholder for what the runbook asks for at Run, such as {device}; none when not given.</param>
/// <param name="uses">The columns of earlier steps' tables whose values are devices it checks; none when not given.</param>
/// <param name="inputs">What its runbook asks for when it is run, and what this run was given; nothing when not given.</param>
public sealed class DeviceChecksStep(
    string id,
    Phrase name,
    Phrase purpose,
    IReadOnlyList<string> dependsOn,
    DeviceChecker checker,
    IReadOnlyList<string>? checks = null,
    IReadOnlyList<string>? devices = null,
    IReadOnlyList<HuntInput>? uses = null,
    RunInputs? inputs = null)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    // The checks each service makes: a service that refuses the sign-in leaves the others to run.
    private static readonly string[][] Services = [["entra"], ["defender", "active"], ["intune", "compliant"], ["antivirus"]];

    /// <summary>The checks a step may make, by the keys the Device checks page and <c>ldo devices check</c> give them, in the order they are shown.</summary>
    public static IReadOnlyList<string> CheckKeys { get; } = ["entra", "defender", "active", "intune", "compliant", "antivirus"];

    /// <summary>The columns of its table, in order: what a step after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Device", "Check", "Result", "Detail"];

    /// <summary>The checks it makes, in the order they are shown.</summary>
    /// <exception cref="ArgumentException">One is not a check it can make.</exception>
    public IReadOnlyList<string> Checks { get; } = checks is { Count: > 0 }
        ? checks.FirstOrDefault(key => !CheckKeys.Contains(key, StringComparer.Ordinal)) is { } unknown
            ? throw new ArgumentException($"{unknown} is not one of {string.Join(", ", CheckKeys)}.", nameof(checks))
            : [.. CheckKeys.Where(key => checks.Contains(key, StringComparer.Ordinal))]
        : CheckKeys;

    /// <summary>The devices it names, each a device name or a placeholder for what the runbook asks for at Run.</summary>
    public IReadOnlyList<string> Devices { get; } = devices ?? [];

    /// <summary>The columns of earlier steps' tables whose values are devices it checks.</summary>
    public IReadOnlyList<HuntInput> Uses { get; } = uses ?? [];

    /// <summary>What its runbook asks for when it is run, and what this run was given.</summary>
    public RunInputs Inputs { get; } = inputs ?? RunInputs.None;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        .. Devices.Count > 0 ? [new StepFact(CloudTexts.DeviceChecksStepDevices.With(), string.Join(", ", Devices.Select(Named)))] : Array.Empty<StepFact>(),
        .. Uses.Select(use => new StepFact(CloudTexts.HuntingUses.With(), CloudTexts.HuntingUsesWhat.Format(new TextValue("name", use.Name), new TextValue("column", use.Column), new TextValue("step", use.StepName)))),
        new StepFact(CloudTexts.DeviceChecksStepChecks.With(), string.Join(", ", Labels(Checks))),
    ];

    /// <summary>What the Device checks page asks of each device for some checks.</summary>
    /// <param name="keys">The checks, by their keys.</param>
    /// <returns>The expectations: none but those.</returns>
    public static DeviceExpectations Expecting(IEnumerable<string> keys)
    {
        HashSet<string> wanted = [.. keys ?? throw new ArgumentNullException(nameof(keys))];
        return new DeviceExpectations
        {
            InEntra = wanted.Contains("entra"),
            Onboarded = wanted.Contains("defender"),
            Active = wanted.Contains("active"),
            InIntune = wanted.Contains("intune"),
            Compliant = wanted.Contains("compliant"),
            AntivirusUpToDate = wanted.Contains("antivirus"),
        };
    }

    /// <summary>The checks' names, as the Device checks page shows them: In Entra, Onboarded and so on.</summary>
    /// <param name="keys">The checks, by their keys.</param>
    /// <returns>Their names, in the order they are shown.</returns>
    public static IReadOnlyList<string> Labels(IEnumerable<string> keys) => [.. Expecting(keys).Checks.Select(check => check.Label.ToString())];

    /// <inheritdoc />
    /// <exception cref="InputException">A device named, or given at Run, is not a device name.</exception>
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        List<StepFact> facts = [];
        List<string> names = Named(earlier, facts);
        if (names.Count == 0)
        {
            return new StepOutcome(CloudTexts.DeviceChecksStepNothing.With(), facts) { NotNeeded = true };
        }

        bool cut = names.Count > MachineNames.Most;
        if (cut)
        {
            facts.Add(new StepFact(CloudTexts.DeviceChecksStepDevices.With(), CloudTexts.DeviceChecksStepFirst.Format(new TextValue("most", MachineNames.Most), new TextValue("count", names.Count))));
            names = [.. names.Take(MachineNames.Most)];
        }

        // Each service on its own, side by side: what one refuses is said, and the rest stand.
        Read[] reads = await Task.WhenAll(Services
            .Select(service => service.Where(Checks.Contains).ToArray())
            .Where(keys => keys.Length > 0)
            .Select(keys => ReadAsync(names, keys, cancellationToken))).ConfigureAwait(false);
        Dictionary<string, string> labels = Expecting(Checks).Checks.ToDictionary(check => check.Key, check => check.Label.ToString(), StringComparer.Ordinal);
        foreach (Read refused in reads.Where(read => read.Refused is not null))
        {
            facts.Add(new StepFact(
                CloudTexts.DeviceChecksStepNotRead.With(),
                CloudTexts.DeviceChecksStepNotReadWhy.Format(new TextValue("checks", string.Join(", ", refused.Keys.Select(key => labels[key]))), new TextValue("why", refused.Refused!))));
        }

        List<IReadOnlyList<string>> rows = [];
        int passed = 0;
        for (int place = 0; place < names.Count; place++)
        {
            CheckOutcome[] outcomes = [.. reads.Where(read => read.Reports is not null).SelectMany(read => read.Reports![place].Outcomes)];
            passed += outcomes.All(outcome => outcome.Status == CheckStatus.Met) ? 1 : 0;
            // Each check, in the order the step names them, that this device did not meet.
            foreach (CheckOutcome missed in Checks
                .Select(key => outcomes.FirstOrDefault(outcome => outcome.Check == key))
                .OfType<CheckOutcome>()
                .Where(outcome => outcome.Status != CheckStatus.Met))
            {
                rows.Add([names[place], labels[missed.Check], (missed.Status == CheckStatus.Error ? CloudTexts.DeviceChecksStepError : CloudTexts.DeviceChecksStepFailed).Format(), missed.Detail]);
            }
        }

        // The checks not made on every device: refused, or failing for some of them.
        string[] notMade =
        [
            .. Checks.Where(key => reads.Any(read => (read.Refused is not null && read.Keys.Contains(key, StringComparer.Ordinal))
                || (read.Reports?.Any(report => report.Outcome(key)?.Status == CheckStatus.Error) ?? false)))
                .Select(key => labels[key]),
        ];
        TextValue[] counted = [new("passed", passed), new("count", names.Count)];
        Phrase summary = notMade.Length == 0
            ? CloudTexts.DeviceChecksStepPassed.With(counted)
            : CloudTexts.DeviceChecksStepUnchecked.With([.. counted, new TextValue("checks", string.Join(", ", notMade))]);
        bool failed = rows.Any(row => row[2] == CloudTexts.DeviceChecksStepFailed.Format());
        return new StepOutcome(summary, facts, new StepTable(Columns, rows), NeedsAttention: failed, Incomplete: cut || notMade.Length > 0);
    }

    // A device as the plan names it: by its name, or what the runbook is given at Run.
    private static string Named(string device) =>
        UsedValues.InputOf(device) is { } input ? CloudTexts.DeviceChecksStepFromInput.Format(new TextValue("name", input)) : device;

    // The devices to check, each once whatever its case, in order: those named and given at Run,
    // then each column used. A name the runbook gives that is not a device name stops the step; a
    // value from an earlier step that is not is left out and counted.
    private List<string> Named(IReadOnlyDictionary<string, StepOutcome> earlier, List<StepFact> facts)
    {
        List<string> names = [];
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        foreach (string device in Devices)
        {
            string value = UsedValues.InputOf(device) is { } input ? UsedValues.Given(input, Inputs, facts) : device;
            if (value.Length > 0 && seen.Add(MachineNames.Host(value)))
            {
                names.Add(MachineNames.Host(value));
            }
        }

        int skipped = 0;
        foreach (HuntInput use in Uses)
        {
            foreach (string value in UsedValues.Of(use, earlier.GetValueOrDefault(use.StepId), facts))
            {
                if (Host(value) is not { } host)
                {
                    skipped++;
                }
                else if (seen.Add(host))
                {
                    names.Add(host);
                }
            }
        }

        if (skipped > 0)
        {
            facts.Add(new StepFact(CloudTexts.DeviceChecksStepSkippedLabel.With(), CloudTexts.DeviceChecksStepSkipped.FormatCount(skipped)));
        }

        return names;
    }

    // A value as a device name, or null when it is not one.
    private static string? Host(string value)
    {
        try
        {
            return MachineNames.Host(value);
        }
        catch (InputException)
        {
            return null;
        }
    }

    // One service's checks on every device, or why it refused them all: a refusal (401 or 403)
    // is the same for every device, and leaves the other services' checks standing.
    private async Task<Read> ReadAsync(IReadOnlyList<string> names, string[] keys, CancellationToken cancellationToken)
    {
        try
        {
            return new Read(keys, await checker.CheckAsync(names, Expecting(keys), cancellationToken).ConfigureAwait(false), null);
        }
        catch (ApiException error) when (error.Status is 401 or 403)
        {
            Problem problem = Problem.From(error);
            return new Read(keys, null, problem.Hint is { } hint ? $"{problem.Text} {hint}" : problem.Text);
        }
    }

    // What one service's checks found on every device, in the devices' order, or why it refused them.
    private sealed record Read(string[] Keys, IReadOnlyList<DeviceCheckReport>? Reports, string? Refused);
}
