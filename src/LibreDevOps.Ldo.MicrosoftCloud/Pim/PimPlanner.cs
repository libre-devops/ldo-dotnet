using System.Diagnostics;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// Makes a plan: reads who is signed in, the roles and, for an activation, each role's settings,
/// then decides each role. Nothing is sent. A role that cannot be planned is a row that blocks the
/// plan until it is left out.
/// </summary>
public sealed class PimPlanner
{
    private static readonly PimArea[] AreaOrder = [PimArea.Azure, PimArea.Entra, PimArea.Groups];
    private readonly PimReader reader;
    private readonly IPrincipals principals;
    private readonly ApiClient resourceManager;
    private readonly ApiClient graph;
    private readonly TimeProvider clock;

    internal PimPlanner(PimReader reader, IPrincipals principals, ApiClient resourceManager, ApiClient graph, TimeProvider clock, PimOptions options)
    {
        this.reader = reader;
        this.principals = principals;
        this.resourceManager = resourceManager;
        this.graph = graph;
        this.clock = clock;
        Options = options;
    }

    /// <summary>The timings and limits it plans with.</summary>
    public PimOptions Options { get; }

    /// <summary>Reads everything a plan needs, then plans each role: Azure first, then Entra, then groups.</summary>
    /// <param name="ask">What is asked. It must pass <see cref="AskRules" /> first.</param>
    /// <param name="progress">Told of each read as it starts and ends.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="ArgumentException">The ask has problems the form should have shown.</exception>
    public Task<Plan<PimChange>> PlanAsync(PimAsk ask, IProgress<PlanReadStep> progress, CancellationToken cancellationToken) =>
        PlanAsync(ask, null, progress, cancellationToken);

    /// <summary>Plans as <see cref="PlanAsync(PimAsk, IProgress{PlanReadStep}, CancellationToken)" /> does, with one area's roles read already, so they are not read again.</summary>
    /// <param name="ask">What is asked. It must pass <see cref="AskRules" /> first.</param>
    /// <param name="known">An area's roles as read just now, or null to read every area.</param>
    /// <param name="progress">Told of each read as it starts and ends.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="ArgumentException">The ask has problems the form should have shown.</exception>
    public async Task<Plan<PimChange>> PlanAsync(PimAsk ask, AreaRead? known, IProgress<PlanReadStep> progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ask);
        ArgumentNullException.ThrowIfNull(progress);
        if (AskRules.Check(ask, Options).Count > 0)
        {
            throw new ArgumentException("Check what is asked with AskRules before planning it.", nameof(ask));
        }

        List<PimChange> rows = [];
        foreach (PimArea area in AreaOrder)
        {
            List<RoleKey> keys = [.. ask.Roles.Where(key => key.Area == area).Distinct()];
            if (keys.Count > 0)
            {
                AreaRead? read = known?.Area == area ? known : null;
                rows.AddRange(await PlanAreaAsync(ask, (area, read), keys, progress, cancellationToken).ConfigureAwait(false));
            }
        }

        return new Plan<PimChange>(rows, clock.GetUtcNow(), Activity.Current?.Context ?? default);
    }

    /// <summary>Shows the request a change would send, with the start time marked as set when sent.</summary>
    /// <param name="change">A change to be made.</param>
    /// <returns>The method, address and body.</returns>
    public RequestPreview Preview(PimChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        WriteRequest request = PimBodies.Build(change, null, Guid.Empty);
        ApiClient client = change.Role.Area == PimArea.Azure ? resourceManager : graph;
        return new RequestPreview(request.Method.Method, client.AddressOf(request), System.Text.Encoding.UTF8.GetString(request.Json.Span));
    }

    private async Task<List<PimChange>> PlanAreaAsync(PimAsk ask, (PimArea Area, AreaRead? Known) where, List<RoleKey> keys, IProgress<PlanReadStep> progress, CancellationToken cancellationToken)
    {
        PimArea area = where.Area;
        string principalId;
        try
        {
            principalId = await StepAsync(progress, PlanReadKind.Principal, area, null, () => principals.ForAsync(area, cancellationToken)).ConfigureAwait(false);
        }
        catch (LdoException error)
        {
            return Blocked(ask, keys, Problem.From(error));
        }

        // A plan cannot go on without the roles: the reader's warning blocks each one asked for.
        AreaRead read = where.Known
            ?? await StepAsync(progress, PlanReadKind.Roles, area, null, () => reader.ReadAreaAsync(area, cancellationToken), failed: result => result.Warning is not null).ConfigureAwait(false);
        if (read.Warning is { } warning)
        {
            return Blocked(ask, keys, warning);
        }

        Dictionary<RoleKey, Standing> byKey = read.Roles.ToDictionary(role => role.Key);
        Dictionary<RoleKey, SettingsRead> settings = ask.Action == PimAction.Activate
            ? await SettingsAsync(keys.Where(byKey.ContainsKey).Select(key => byKey[key]).Where(NeedsSettings), progress, cancellationToken).ConfigureAwait(false)
            : [];
        DateTimeOffset now = clock.GetUtcNow();
        List<PimChange> rows = [];
        foreach (RoleKey key in keys)
        {
            rows.Add(byKey.TryGetValue(key, out Standing? role)
                ? PlanRules.Plan(ask, role, principalId, settings.GetValueOrDefault(key), now, Options)
                : PlanRules.CannotPlan(ask, key, key.RoleId, null, Problem.Of(CloudTexts.PimPlanNotYours.With(new TextValue("name", key.RoleId)), CloudTexts.PimPlanNotYoursHint.With(), ProblemKind.Other)));
        }

        return rows;
    }

    private static List<PimChange> Blocked(PimAsk ask, List<RoleKey> keys, Problem problem) =>
        [.. keys.Select(key => PlanRules.CannotPlan(ask, key, key.RoleId, null, problem))];

    private async Task<Dictionary<RoleKey, SettingsRead>> SettingsAsync(IEnumerable<Standing> roles, IProgress<PlanReadStep> progress, CancellationToken cancellationToken)
    {
        Dictionary<RoleKey, SettingsRead> found = [];
        Lock gate = new();
        await Parallel.ForEachAsync(roles, new ParallelOptions { MaxDegreeOfParallelism = Options.SettingsAtOnce, CancellationToken = cancellationToken }, async (role, token) =>
        {
            SettingsRead read = await StepAsync(progress, PlanReadKind.Settings, role.Key.Area, role.Key, () => reader.ReadSettingsAsync(role, token), failed: result => result.Problem is not null).ConfigureAwait(false);
            lock (gate)
            {
                found[role.Key] = read;
            }
        }).ConfigureAwait(false);
        return found;
    }

    private async Task<T> StepAsync<T>(IProgress<PlanReadStep> progress, PlanReadKind kind, PimArea area, RoleKey? role, Func<Task<T>> read, Func<T, bool>? failed = null)
    {
        long started = clock.GetTimestamp();
        progress.Report(new PlanReadStep(kind, area, role, ReadStepState.Started, null));
        try
        {
            T result = await read().ConfigureAwait(false);
            progress.Report(new PlanReadStep(kind, area, role, failed?.Invoke(result) == true ? ReadStepState.Failed : ReadStepState.Done, clock.GetElapsedTime(started)));
            return result;
        }
        catch (LdoException)
        {
            progress.Report(new PlanReadStep(kind, area, role, ReadStepState.Failed, clock.GetElapsedTime(started)));
            throw;
        }
    }

    private static bool NeedsSettings(Standing role) => role.Eligible is not null && role.Active is null && role.Waiting is null && role.InProgress is null;
}
