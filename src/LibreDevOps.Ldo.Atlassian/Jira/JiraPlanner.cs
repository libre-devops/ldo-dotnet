using System.Diagnostics;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// Plans a change to some issues, as <c>ldo jira assign</c>, <c>transition</c>, <c>label</c> and
/// <c>comment</c> do: it reads each issue and only what the ask needs of it (the person asked for,
/// the moves it can make, the comments it has), and gives only the difference. So asking twice
/// changes nothing the second time. Nothing is sent here.
/// </summary>
public sealed class JiraPlanner
{
    // How many people a hint names before it stops.
    private const int Named = 10;

    private readonly JiraClient jira;
    private readonly TimeProvider clock;

    internal JiraPlanner(JiraClient jira, TimeProvider clock)
    {
        this.jira = jira;
        this.clock = clock;
    }

    /// <summary>Gives what the ask would change about each issue, read as it stands, in the order given.</summary>
    /// <param name="keys">The issues' keys; one named twice is planned once.</param>
    /// <param name="ask">What to make of them, checked with <see cref="JiraAsk.Problem"/> first.</param>
    /// <param name="cancellationToken">Ends the reads.</param>
    /// <returns>The plan: for each issue a row for each change, one saying it is as asked already, or one saying why it cannot be changed.</returns>
    /// <exception cref="ArgumentException">The ask has a problem.</exception>
    public async Task<Plan<JiraChange>> PlanAsync(IReadOnlyList<string> keys, JiraAsk ask, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(ask);
        JiraAsk wanted = ask.Clean();
        (JiraPerson? me, Problem? noMe) = wanted.AssigneeIsMe ? await MeAsync(cancellationToken).ConfigureAwait(false) : (null, null);
        Dictionary<string, (JiraPerson? Person, Problem? Problem)> people = new(StringComparer.Ordinal);
        List<JiraChange> rows = [];
        foreach (string asked in keys.Select(key => key.Trim().ToUpperInvariant()).Distinct(StringComparer.Ordinal))
        {
            rows.AddRange(noMe is null ? await PlanOneAsync(asked, wanted, me, people, cancellationToken).ConfigureAwait(false) : [Unplanned(asked, null, noMe)]);
        }

        return new Plan<JiraChange>(rows, clock.GetUtcNow(), Activity.Current?.Context ?? default);
    }

    /// <summary>Gives the one person a text means among those a search found: whoever has exactly that name or email, else the only one found.</summary>
    /// <param name="found">Those the search found.</param>
    /// <param name="text">What was asked for.</param>
    /// <param name="project">The project searched, for the words.</param>
    /// <returns>The person, or the problem: nobody, or several.</returns>
    public static (JiraPerson? Person, Problem? Problem) Chosen(IReadOnlyList<JiraPerson> found, string text, string project)
    {
        ArgumentNullException.ThrowIfNull(found);
        List<JiraPerson> active = [.. found.Where(person => person.Active)];
        List<JiraPerson> exact = [.. active.Where(person => Same(person.Email ?? string.Empty, text) || Same(person.DisplayName, text))];
        if (exact.Count == 1)
        {
            return (exact[0], null);
        }

        if (exact.Count == 0 && active.Count == 1)
        {
            return (active[0], null);
        }

        if (active.Count == 0)
        {
            return (null, Problem.Of(AtlassianTexts.PersonNone.With(new TextValue("project", project), new TextValue("text", text)), AtlassianTexts.PersonNoneHint.With(), ProblemKind.Input));
        }

        List<JiraPerson> several = exact.Count > 0 ? exact : active;
        IEnumerable<string> shown = several.Take(Named).Select(person => person.DisplayName);
        string names = string.Join(", ", several.Count > Named ? shown.Append(AtlassianTexts.PersonMore.Format(new TextValue("count", several.Count - Named))) : shown);
        return (null, Problem.Of(
            AtlassianTexts.PersonSeveral.With(new TextValue("count", several.Count), new TextValue("project", project), new TextValue("text", text)),
            AtlassianTexts.PersonSeveralHint.With(new TextValue("names", names)),
            ProblemKind.Input));
    }

    /// <summary>Gives the one transition that takes an issue to a status, by the name <paramref name="via"/> when one is given.</summary>
    /// <param name="issue">The issue.</param>
    /// <param name="status">The status asked for.</param>
    /// <param name="via">The transition's name, or null.</param>
    /// <param name="moves">The moves it can make now.</param>
    /// <returns>The transition, or why there is none to take.</returns>
    public static (JiraTransition? Move, Problem? Problem) Move(JiraIssue issue, string status, string? via, IReadOnlyList<JiraTransition> moves)
    {
        ArgumentNullException.ThrowIfNull(issue);
        ArgumentNullException.ThrowIfNull(moves);
        List<JiraTransition> leading = [.. moves.Where(move => Same(move.To, status) && (via is null || Same(move.Name, via)))];
        TextValue key = new("issue", issue.Key);
        TextValue from = new("from", issue.Status);
        TextValue to = new("to", status);
        if (leading.Count == 1)
        {
            JiraTransition move = leading[0];
            return move.Needs.Count == 0
                ? (move, null)
                : (null, Problem.Of(AtlassianTexts.MoveNeeds.With(key, new TextValue("move", move.Name), new TextValue("fields", string.Join(", ", move.Needs))), AtlassianTexts.MoveNeedsHint.With(), ProblemKind.Input));
        }

        if (leading.Count > 1)
        {
            return (null, Problem.Of(
                AtlassianTexts.MoveSeveral.With(new TextValue("count", leading.Count), key, from, to),
                AtlassianTexts.MoveSeveralHint.With(new TextValue("names", string.Join(", ", leading.Select(move => move.Name)))),
                ProblemKind.Input));
        }

        Phrase what = via is null ? AtlassianTexts.MoveNone.With(key, from, to) : AtlassianTexts.MoveNoneBy.With(key, from, to, new TextValue("via", via));
        Phrase hint = moves.Count > 0
            ? AtlassianTexts.MoveNoneHint.With(new TextValue("ways", string.Join(", ", moves.Select(move => AtlassianTexts.MoveWay.Format(new TextValue("to", move.To), new TextValue("name", move.Name))))))
            : AtlassianTexts.MoveNowhere.With();
        return (null, Problem.Of(what, hint, ProblemKind.Input));
    }

    // Whether two names are one, whatever the case of their letters.
    internal static bool Same(string first, string second) => string.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);

    private static JiraChange Unplanned(string asked, JiraIssue? issue, Problem problem) => new()
    {
        Key = asked,
        Name = issue is null ? asked : Name(issue),
        State = PlannedState.CannotPlan,
        Problem = problem,
        Asked = asked,
        Issue = issue ?? new JiraIssue(asked, string.Empty, string.Empty, false, null, null),
    };

    private static string Name(JiraIssue issue) => AtlassianTexts.ChangeName.Format(new TextValue("key", issue.Key), new TextValue("summary", issue.Summary));

    private async Task<IReadOnlyList<JiraChange>> PlanOneAsync(string asked, JiraAsk wanted, JiraPerson? me, Dictionary<string, (JiraPerson? Person, Problem? Problem)> people, CancellationToken cancellationToken)
    {
        JiraIssue issue;
        try
        {
            issue = await jira.IssueAsync(asked, cancellationToken).ConfigureAwait(false);
        }
        catch (LdoException error)
        {
            return [Unplanned(asked, null, Problem.From(error))];
        }

        try
        {
            List<JiraChange> rows = [];
            JiraChange row = new() { Key = asked, Name = Name(issue), State = PlannedState.WillChange, Asked = asked, Issue = issue };

            // Who gets it: one search a project, as who can be given issues is the project's to say.
            JiraPerson? person = me;
            if (wanted.Assignee is { Length: > 0 } text)
            {
                if (!people.TryGetValue(issue.Project, out (JiraPerson? Person, Problem? Problem) found))
                {
                    found = Chosen(await jira.AssignableAsync(issue.Project, text, cancellationToken).ConfigureAwait(false), text, issue.Project);
                    people[issue.Project] = found;
                }

                if (found.Problem is { } nobody)
                {
                    return [Unplanned(asked, issue, nobody)];
                }

                person = found.Person;
            }

            if ((wanted.AssigneeIsMe || wanted.Assignee is not null) && (person?.AccountId ?? string.Empty) != (issue.AssigneeId ?? string.Empty))
            {
                rows.Add(row with { Key = JiraChange.KeyOf(asked, JiraChangeKind.Assignee), Kind = JiraChangeKind.Assignee, AccountId = person?.AccountId ?? string.Empty, AssigneeName = person?.DisplayName });
            }

            List<string> removed = [.. wanted.RemoveLabels.Where(issue.Labels.Contains)];
            List<string> added = [.. wanted.AddLabels.Where(label => !issue.Labels.Contains(label))];
            if (removed.Count > 0 || added.Count > 0)
            {
                rows.Add(row with { Key = JiraChange.KeyOf(asked, JiraChangeKind.Labels), Kind = JiraChangeKind.Labels, LabelsRemoved = removed, LabelsAdded = added });
            }

            if (wanted.Status is { } status && !Same(issue.Status, status))
            {
                (JiraTransition? move, Problem? stuck) = Move(issue, status, wanted.Via, await jira.TransitionsAsync(issue.Key, cancellationToken).ConfigureAwait(false));
                if (stuck is not null)
                {
                    return [Unplanned(asked, issue, stuck)];
                }

                rows.Add(row with { Key = JiraChange.KeyOf(asked, JiraChangeKind.Status), Kind = JiraChangeKind.Status, Transition = move });
            }

            // A comment cannot be taken back, so one saying exactly this already is not added again.
            if (wanted.Comment is { } comment && !(await jira.CommentsAsync(issue.Key, cancellationToken).ConfigureAwait(false)).Contains(comment, StringComparer.Ordinal))
            {
                rows.Add(row with { Key = JiraChange.KeyOf(asked, JiraChangeKind.Comment), Kind = JiraChangeKind.Comment, Comment = comment });
            }

            return rows.Count > 0 ? rows : [row with { State = PlannedState.AsAskedAlready }];
        }
        catch (LdoException error)
        {
            return [Unplanned(asked, issue, Problem.From(error))];
        }
    }

    private async Task<(JiraPerson? Me, Problem? Problem)> MeAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await jira.MyselfAsync(cancellationToken).ConfigureAwait(false), null);
        }
        catch (LdoException error)
        {
            return (null, Problem.From(error));
        }
    }
}
