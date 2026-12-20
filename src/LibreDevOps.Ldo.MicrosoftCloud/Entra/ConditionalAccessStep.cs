using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>
/// A runbook step that reads the tenant's Conditional Access policies, changing nothing, and lists
/// those created or modified over a window, the latest first: in any state, or in one (enabled,
/// report-only or disabled). It expects none, so any policy listed needs attention: a change to who
/// may sign in, and how, is one to look at.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="reader">Reads the policies.</param>
/// <param name="clock">Tells the time the window ends at.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="window">How far back a change is listed.</param>
/// <param name="state">Which policies it lists: enabled, report-only, disabled, or any.</param>
public sealed class ConditionalAccessStep(
    string id,
    Phrase name,
    Phrase purpose,
    ConditionalAccessReader reader,
    TimeProvider clock,
    IReadOnlyList<string> dependsOn,
    HuntWindow window = HuntWindow.LastWeek,
    string state = "any")
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The most policies the table lists; the summary counts them all.</summary>
    public const int MostRows = 500;

    /// <summary>Which policies a step may list, as the settings file names them: enabled, report-only, disabled, or any.</summary>
    public static IReadOnlyList<string> States { get; } = ["enabled", "report-only", "disabled", "any"];

    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Policy", "State", "Modified", "Created", "Id"];

    /// <summary>How far back a change is listed.</summary>
    public HuntWindow Window { get; } = window;

    /// <summary>Which policies it lists: enabled, report-only, disabled or any.</summary>
    /// <exception cref="ArgumentException">It is none of those.</exception>
    public string State { get; } = States.Contains(state, StringComparer.Ordinal)
        ? state
        : throw new ArgumentException($"The state {state} is not enabled, report-only, disabled or any.", nameof(state));

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        new StepFact(CloudTexts.HuntingWindow.With(), CloudTexts.CaStepChanged.Format(new TextValue("span", HuntWindows.Span(Window).ToString()))),
        new StepFact(CloudTexts.CaStepStateLabel.With(), (Wanted() is { } wanted ? Word(wanted) : CloudTexts.CaStepAnyState).Format()),
        new StepFact(CloudTexts.HuntingExpect.With(), CloudTexts.CaStepExpect.Format()),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        // The window ends now, and a policy never modified counts from when it was made.
        DateTimeOffset since = clock.GetUtcNow() - HuntWindows.Length(Window);
        PolicyState? wanted = Wanted();
        IReadOnlyList<ConditionalAccessPolicy> policies = await reader.PoliciesAsync(cancellationToken).ConfigureAwait(false);
        ConditionalAccessPolicy[] changed =
        [
            .. policies.Where(policy => policy.Changed >= since && (wanted is null || policy.State == wanted))
                .OrderByDescending(policy => policy.Changed)
                .ThenBy(policy => policy.Name, StringComparer.OrdinalIgnoreCase),
        ];
        List<StepFact> facts = [];
        if (changed.Length > MostRows)
        {
            facts.Add(new StepFact(CloudTexts.CaStepShowing.With(), CloudTexts.CaStepFirst.Format(new TextValue("most", MostRows), new TextValue("count", changed.Length))));
        }

        StepTable table = new(Columns, [.. changed.Take(MostRows).Select(Row)]);
        return new StepOutcome(Summary(changed.Length, wanted), facts, table, NeedsAttention: changed.Length > 0);
    }

    private PolicyState? Wanted() => State switch
    {
        "enabled" => PolicyState.On,
        "report-only" => PolicyState.ReportOnly,
        "disabled" => PolicyState.Off,
        _ => null,
    };

    private Phrase Summary(int count, PolicyState? wanted)
    {
        TextValue span = new("span", HuntWindows.Span(Window).ToString());
        if (wanted is not { } only)
        {
            return count switch
            {
                0 => CloudTexts.CaStepNone.With(span),
                1 => CloudTexts.CaStepFoundOne.With(span),
                _ => CloudTexts.CaStepFoundMany.With(new TextValue("count", count), span),
            };
        }

        TextValue named = new("state", Word(only).Format());
        return count switch
        {
            0 => CloudTexts.CaStepNoneIn.With(named, span),
            1 => CloudTexts.CaStepFoundOneIn.With(named, span),
            _ => CloudTexts.CaStepFoundManyIn.With(new TextValue("count", count), named, span),
        };
    }

    private static TextEntry Word(PolicyState state) => state switch
    {
        PolicyState.On => CloudTexts.CaStepEnabled,
        PolicyState.ReportOnly => CloudTexts.CaStepReportOnly,
        PolicyState.Off or _ => CloudTexts.CaStepDisabled,
    };

    private static IReadOnlyList<string> Row(ConditionalAccessPolicy policy) =>
    [
        policy.Name,
        Word(policy.State).Format(),
        Time(policy.Modified),
        Time(policy.Created),
        policy.Id,
    ];

    private static string Time(DateTimeOffset? when) =>
        when?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty;
}
