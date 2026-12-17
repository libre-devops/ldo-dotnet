using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// A runbook step that lists the devices Defender for Endpoint has not seen for a number of days,
/// the one silent longest first, changing nothing. Like a hunt it can expect none or some, and
/// needs a look when what it finds is not that.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="reader">Reads the devices.</param>
/// <param name="dependsOn">The steps it waits for.</param>
/// <param name="days">How many days without a report makes a device stale.</param>
/// <param name="expect">What it expects.</param>
public sealed class DevicesStep(
    string id,
    Phrase name,
    Phrase purpose,
    MachineReader reader,
    IReadOnlyList<string> dependsOn,
    int days = 30,
    HuntExpect expect = HuntExpect.Anything)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Device", "Health", "LastSeen", "Os", "DeviceGroup", "Id"];

    /// <summary>How many days without a report makes a device stale.</summary>
    public int Days { get; } = days;

    /// <summary>What it expects.</summary>
    public HuntExpect Expect { get; } = expect;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.DevicesStepOlder.With(), CloudTexts.DevicesStepDays.Format(new TextValue("days", days))),
        .. Expected(expect) is { } words ? [new StepFact(CloudTexts.HuntingExpect.With(), words)] : Array.Empty<StepFact>(),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        IReadOnlyList<Machine> stale = await reader.StaleAsync(TimeSpan.FromDays(Days), cancellationToken).ConfigureAwait(false);
        bool met = HuntExpects.Met(Expect, stale.Count);
        return new StepOutcome(met ? Summary(stale.Count) : Unexpected(stale.Count), [], new StepTable(Columns, [.. stale.Select(Row)]), NeedsAttention: !met);
    }

    private static string? Expected(HuntExpect expect) => expect switch
    {
        HuntExpect.NoRows => CloudTexts.DevicesStepExpectNone.Format(),
        HuntExpect.SomeRows => CloudTexts.DevicesStepExpectSome.Format(),
        HuntExpect.Anything or _ => null,
    };

    private static IReadOnlyList<string> Row(Machine machine) =>
    [
        machine.Name,
        machine.Health,
        machine.LastSeen?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty,
        $"{machine.OsPlatform} {machine.OsVersion}".Trim(),
        machine.DeviceGroup,
        machine.Id,
    ];

    private Phrase Summary(int count) => count switch
    {
        0 => CloudTexts.DevicesStepNone.With(new TextValue("days", Days)),
        1 => CloudTexts.DevicesStepFoundOne.With(new TextValue("days", Days)),
        _ => CloudTexts.DevicesStepFoundMany.With(new TextValue("count", count), new TextValue("days", Days)),
    };

    // What was found when it is not what was expected: devices gone quiet where none should be,
    // or none where some should be.
    private Phrase Unexpected(int count) => count switch
    {
        0 => CloudTexts.DevicesStepMissing.With(new TextValue("days", Days)),
        1 => CloudTexts.DevicesStepUnexpectedOne.With(new TextValue("days", Days)),
        _ => CloudTexts.DevicesStepUnexpectedMany.With(new TextValue("count", count), new TextValue("days", Days)),
    };
}
