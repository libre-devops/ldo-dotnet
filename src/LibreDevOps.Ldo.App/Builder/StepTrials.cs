using System.Text.Json;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// Tries one step of a runbook being built on its own, from its card: a runbook of two steps, the
/// runbook's sign-in and the step as the card has it, saved or not, built over the open session as
/// a saved runbook is and run by the same runner. A step that only reads runs; one that changes
/// something is previewed and sends nothing. Nothing is kept: no history, no report. Its trace is a
/// run's, its root named <c>try.</c> then the runbook's id and the step's.
/// </summary>
/// <param name="session">The open Microsoft profile's session.</param>
/// <param name="jira">The Atlassian profile's session, or null when there is none.</param>
/// <param name="clock">Tells the time.</param>
/// <param name="apis">The APIs the settings file names, which an HTTP request step reads; none when null.</param>
public sealed class StepTrials(ProfileSession session, AtlassianSession? jira, TimeProvider clock, HttpApis? apis = null)
{
    /// <summary>The id of a try's first step, its sign-in.</summary>
    public const string SignInId = "sign-in";

    /// <summary>The id of the step tried, whatever its own.</summary>
    public const string StepId = "step";

    private readonly RunbookBuilder builder = new(session, jira, clock, apis);
    private readonly RunbookRunner runner = new(clock);

    /// <summary>Tells the time, and the time zone its tables show times in.</summary>
    public TimeProvider Clock => clock;

    /// <summary>
    /// How a step can be tried, by what it does: not at all when it asks the person, as a manual
    /// check does, or when it signs in, as every try starts by doing; previewed when it changes
    /// something; run when it only reads.
    /// </summary>
    /// <param name="step">The step, as built.</param>
    /// <returns>How it can be tried.</returns>
    public static TrialWay WayOf(RunbookStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return step.AsksPerson || step.Kind == StepKind.SignIn ? TrialWay.None
            : step.Changes ? TrialWay.Preview
            : TrialWay.Run;
    }

    /// <summary>How a step of a runbook being built can be tried, as its settings are now.</summary>
    /// <param name="draft">The runbook, as the builder has it.</param>
    /// <param name="step">The step, as its card has it.</param>
    /// <returns>How it can be tried, or null when it can't be built as it is, such as a manual check with no instructions yet.</returns>
    public TrialWay? WayOf(RunbookSettings draft, StepSettings step) => Built(draft, step) is { } built ? WayOf(built) : null;

    /// <summary>The step as a try of it builds it.</summary>
    /// <param name="draft">The runbook, as the builder has it.</param>
    /// <param name="step">The step, as its card has it.</param>
    /// <returns>The step, or null when it can't be built as it is.</returns>
    public RunbookStep? Built(RunbookSettings draft, StepSettings step)
    {
        try
        {
            return Build(draft, step).Steps[^1];
        }
        catch (Exception unbuilt) when (IsUnbuilt(unbuilt))
        {
            return null;
        }
    }

    /// <summary>
    /// The runbook that tries a step: the runbook's own sign-in, so one set to another profile stops
    /// there as its run would, and the step as its card has it, waiting for the sign-in. A step that
    /// records the checks it waits for, which don't run in a try, waits for nothing and records
    /// none; an HTTP request, which signs in to its own API, waits for nothing too. Only what the
    /// step uses of what the runbook asks for at Run is asked for.
    /// </summary>
    /// <param name="draft">The runbook, as the builder has it.</param>
    /// <param name="step">The step, as its card has it.</param>
    /// <returns>The runbook of two steps, the step last.</returns>
    /// <exception cref="ArgumentException">The step can't be built as it is.</exception>
    /// <exception cref="LdoException">The step can't be built as it is, such as a new issue's project that isn't one.</exception>
    public Runbook Build(RunbookSettings draft, StepSettings step)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(step);
        SignInStepSettings signIn = draft.Steps.OfType<SignInStepSettings>().FirstOrDefault() is { } own
            ? own with { Basics = own.Basics with { Id = SignInId, After = [], OnlyIf = null } }
            : new SignInStepSettings(new StepBasics(SignInId, null, null, [], string.Empty));
        StepSettings tried = step with { Basics = step.Basics with { Id = StepId, After = Records(step) || step is HttpStepSettings ? [] : [SignInId], OnlyIf = null } };
        IReadOnlyList<RunInput> used = Used(draft, step);
        RunbookSettings both = new($"try.{draft.Id}.{step.Basics.Id}", draft.Name, draft.Purpose, [signIn, tried], used.Count > 0 ? used : null);
        return builder.Build(both);
    }

    /// <summary>
    /// What the step uses of what its runbook asks for at Run, in the runbook's order: each input its
    /// settings name in braces, as a Jira comment does; each a hunt's query calls by name; and every
    /// one for a new Jira issue whose summary names none, as its summary then ends with what was given.
    /// </summary>
    /// <param name="draft">The runbook, as the builder has it.</param>
    /// <param name="step">The step, as its card has it.</param>
    /// <returns>The inputs it uses.</returns>
    public static IReadOnlyList<RunInput> Used(RunbookSettings draft, StepSettings step)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(step);
        IReadOnlyList<RunInput> asked = draft.Inputs ?? [];
        if (asked.Count == 0)
        {
            return [];
        }

        HashSet<string> named = [.. RunText.Names(Written(step).GetRawText())];
        if (step is HuntStepSettings hunt)
        {
            named.UnionWith(KqlTokenizer.Tokenize(hunt.Query).Where(token => token.Kind == KqlTokenKind.Identifier).Select(token => hunt.Query[token.Start..(token.Start + token.Length)]));
        }

        bool summaryNamesNone = step is JiraIssueStepSettings raise && !RunText.Names(raise.Summary ?? string.Empty).Any(name => asked.Any(input => input.Name == name));
        return summaryNamesNone ? asked : [.. asked.Where(input => named.Contains(input.Name))];
    }

    /// <summary>
    /// The columns of earlier steps the step is given as lists (<c>use</c> in the settings file), as
    /// its settings write them: none of those steps runs in a try, so each list is empty, as it is in a
    /// run where the step it comes from didn't run.
    /// </summary>
    /// <param name="step">The step, as its card has it.</param>
    /// <returns>Each list's name and the id of the step it comes from, in order.</returns>
    public static IReadOnlyList<(string Name, string Step)> Lists(StepSettings step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return Written(step).TryGetProperty("use", out JsonElement uses) && uses.ValueKind == JsonValueKind.Array
            ? [.. uses.EnumerateArray().Select(use => (use.GetProperty("as").GetString() ?? string.Empty, use.GetProperty("step").GetString() ?? string.Empty))]
            : [];
    }

    /// <summary>
    /// Runs a try: a step that only reads as a run runs it, and one that changes something as a
    /// preview does, sending nothing. Nothing is kept from either.
    /// </summary>
    /// <param name="runbook">The try's runbook (<see cref="Build" />).</param>
    /// <param name="onChange">Told each time a step starts, finishes or is skipped, on whichever thread that happens.</param>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>Where each step stands at the end, the sign-in first.</returns>
    public Task<IReadOnlyList<StepReport>> RunAsync(Runbook runbook, Action<StepReport> onChange, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(runbook);

        // Asked of the step as built, whatever its card was told: a step that changes something is
        // only ever previewed.
        return WayOf(runbook.Steps[^1]) == TrialWay.Run
            ? runner.RunAsync(runbook, [], onChange, cancellationToken)
            : runner.PreviewAsync(runbook, onChange, new HashSet<string>(StringComparer.Ordinal), cancellationToken);
    }

    /// <summary>Whether an error is one a step's settings give when it can't be built as they are.</summary>
    /// <param name="error">The error.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsUnbuilt(Exception error) => error is ArgumentException or InvalidOperationException or LdoException;

    // A step that records the checks it waits for in Jira, as the builder's cards have them.
    private static bool Records(StepSettings step) => step is JiraStepSettings or JiraIssueStepSettings;

    // The step as the settings file writes it, its own name and description left out: they are
    // never filled in.
    private static JsonElement Written(StepSettings step)
    {
        StepSettings plain = step with { Basics = step.Basics with { Name = null, Purpose = null } };
        using JsonDocument written = JsonDocument.Parse(RunbookJson.Write([new RunbookSettings(StepId, StepId, null, [plain])]));
        return written.RootElement.GetProperty(RunbookSettings.Section).GetProperty(StepId).GetProperty("steps")[0].Clone();
    }
}
