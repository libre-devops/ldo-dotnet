using System.Diagnostics;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// Plans changes to incidents: reads each one first, then works out only what differs from what
/// was asked. An incident already as asked is left alone, a comment that is already there is not
/// added again, and a merged incident is not changed. Nothing is sent here.
/// </summary>
public sealed class IncidentPlanner
{
    private readonly IncidentReader reader;
    private readonly ApiClient graph;
    private readonly TimeProvider clock;

    internal IncidentPlanner(IncidentReader reader, ApiClient graph, TimeProvider clock)
    {
        this.reader = reader;
        this.graph = graph;
        this.clock = clock;
    }

    /// <summary>Reads each incident and plans what the ask would change on it: a row an incident, or two when it gets a comment too.</summary>
    /// <param name="ids">The incidents' ids.</param>
    /// <param name="ask">What is asked. It must have no <see cref="IncidentAsk.Problem" />.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="ArgumentException">The ask has a problem the form should have shown.</exception>
    public async Task<Plan<IncidentChange>> PlanAsync(IReadOnlyList<string> ids, IncidentAsk ask, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Problem() is not null)
        {
            throw new ArgumentException("Check the ask with Problem before planning.", nameof(ask));
        }

        (string? me, Problem? noMe) = ask.OwnerIsMe ? await MeAsync(cancellationToken).ConfigureAwait(false) : (null, null);
        IncidentAsk asked = me is null ? ask : ask with { Owner = me };
        List<IncidentChange> rows = [];
        foreach (string id in ids.Select(IncidentReader.Id).Distinct(StringComparer.Ordinal))
        {
            rows.AddRange(noMe is null ? await PlanOneAsync(id, asked, cancellationToken).ConfigureAwait(false) : [Unplanned(id, noMe)]);
        }

        return new Plan<IncidentChange>(rows, clock.GetUtcNow(), Activity.Current?.Context ?? default);
    }

    /// <summary>The key of an incident's comment row.</summary>
    /// <param name="id">The incident's id.</param>
    /// <returns>The key.</returns>
    public static string CommentKey(string id) => id + " comment";

    /// <summary>What the ask would change on an incident as read.</summary>
    /// <param name="incident">The incident.</param>
    /// <param name="ask">The ask, with the owner named.</param>
    /// <returns>Its rows: one, or the fields and then the comment.</returns>
    internal static IReadOnlyList<IncidentChange> Plan(Incident incident, IncidentAsk ask)
    {
        IncidentChange row = new()
        {
            Key = incident.Id,
            Name = CloudTexts.IncidentRowName.Format(new TextValue("id", incident.Id), new TextValue("title", incident.Title)),
            State = PlannedState.LeftAlone,
            Incident = incident,
        };
        if (incident.Status == "redirected")
        {
            return [row with { Problem = Problem.Of(CloudTexts.IncidentMerged.With(new TextValue("id", incident.Id), new TextValue("into", incident.RedirectedTo)), null, ProblemKind.Other) }];
        }

        bool verdict = ask.Classification is not null
            && (ask.Classification != Given(incident.Classification) || (ask.Determination ?? IncidentVerdicts.NotSet) != Given(incident.Determination));
        string? comment = ask.Comment?.Trim() is { Length: > 0 } text && !incident.Comments.Any(said => said.Trim() == text) ? text : null;
        row = row with
        {
            Owner = ask.Owner is { } owner && !string.Equals(owner.Trim(), incident.AssignedTo, StringComparison.OrdinalIgnoreCase) ? owner.Trim() : null,
            Status = ask.Status is { } status && status != incident.Status ? status : null,
            Classification = verdict ? ask.Classification : null,
            Determination = verdict ? ask.Determination ?? IncidentVerdicts.NotSet : null,
            ResolvingComment = ask.ResolvingComment?.Trim() is { } why && why != incident.ResolvingComment.Trim() ? why : null,
            Tags = Tags(incident.CustomTags, ask),
        };
        IncidentChange said = new() { Key = CommentKey(incident.Id), Name = row.Name, State = PlannedState.WillChange, Incident = incident, Comment = comment };
        return (row.ChangesFields, comment is not null) switch
        {
            (true, true) => [row with { State = PlannedState.WillChange }, said],
            (true, false) => [row with { State = PlannedState.WillChange }],
            (false, true) => [said],
            _ => [row with { State = PlannedState.AsAskedAlready }],
        };
    }

    private async Task<IReadOnlyList<IncidentChange>> PlanOneAsync(string id, IncidentAsk ask, CancellationToken cancellationToken)
    {
        try
        {
            return Plan(await reader.ReadAsync(id, cancellationToken).ConfigureAwait(false), ask);
        }
        catch (LdoException error)
        {
            return [Unplanned(id, Problem.From(error))];
        }
    }

    private static IncidentChange Unplanned(string id, Problem problem) => new()
    {
        Key = id,
        Name = id,
        State = PlannedState.CannotPlan,
        Problem = problem,
        Incident = new Incident(id, string.Empty, string.Empty, string.Empty, null, null, string.Empty, string.Empty, string.Empty, null, [], []),
    };

    // Who "me" is: the signed-in person's name. A profile that signs in as an app is nobody.
    private async Task<(string? Me, Problem? Problem)> MeAsync(CancellationToken cancellationToken)
    {
        try
        {
            ApiResponse answer = await graph.GetAsync(new ReadRequest("/v1.0/me", "/v1.0/me", [new("$select", "userPrincipalName")]), cancellationToken).ConfigureAwait(false);
            string name = JsonFields.Text(answer.Body, "userPrincipalName");
            return name.Length > 0 ? (name, null) : (null, Problem.Of(CloudTexts.IncidentNoMe.With(), null, ProblemKind.Other));
        }
        catch (ApiException error) when (error.Status is 400 or 404)
        {
            return (null, Problem.Of(CloudTexts.IncidentNoMe.With(), null, ProblemKind.Other));
        }
        catch (LdoException error)
        {
            return (null, Problem.From(error));
        }
    }

    // The tags people gave it, less those taken away, then those added that it has not: null
    // when that is what it has already.
    private static List<string>? Tags(IReadOnlyList<string> current, IncidentAsk ask)
    {
        if (ask.AddTags.Count == 0 && ask.RemoveTags.Count == 0)
        {
            return null;
        }

        List<string> tags = [.. current.Where(tag => !ask.RemoveTags.Contains(tag.Trim(), StringComparer.OrdinalIgnoreCase))];
        // The check runs as each tag comes, so a tag asked twice is added once.
        foreach (string tag in ask.AddTags.Select(tag => tag.Trim()).Where(tag => !tags.Contains(tag, StringComparer.OrdinalIgnoreCase)))
        {
            tags.Add(tag);
        }

        return tags.SequenceEqual(current, StringComparer.Ordinal) ? null : tags;
    }

    private static string Given(string value) => value is { Length: > 0 } and not "unknownFutureValue" ? value : IncidentVerdicts.NotSet;
}
