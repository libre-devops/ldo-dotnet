using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Orders, de-duplicates and joins an area's lists, as the other ldo tools do.</summary>
internal static class Standings
{
    /// <summary>Joins the lists into one row for each role: the eligible roles in their order, then those only active.</summary>
    /// <param name="lists">The area's lists.</param>
    /// <param name="now">The time now, to tell an activation still in progress from one whose time is over.</param>
    /// <returns>The rows.</returns>
    public static IReadOnlyList<Standing> Join(RoleLists lists, DateTimeOffset now)
    {
        List<RoleKey> order = [];
        Dictionary<RoleKey, PimAssignment> eligible = [];
        Dictionary<RoleKey, List<PimAssignment>> active = [];
        // The first record of a role is the one kept.
        foreach (PimAssignment role in lists.Eligible.DistinctBy(role => role.Key))
        {
            eligible[role.Key] = role;
            order.Add(role.Key);
        }

        foreach (PimAssignment role in lists.Active)
        {
            if (!active.TryGetValue(role.Key, out List<PimAssignment>? held))
            {
                active[role.Key] = held = [];
                if (!eligible.ContainsKey(role.Key))
                {
                    order.Add(role.Key);
                }
            }

            held.Add(role);
        }

        List<Standing> rows = [];
        foreach (RoleKey key in order)
        {
            PimAssignment? canActivate = eligible.GetValueOrDefault(key);
            PimAssignment? holding = active.TryGetValue(key, out List<PimAssignment>? held) ? held.Find(role => role.Activated) ?? held[0] : null;
            PimAssignment named = canActivate ?? holding!;
            PimRequest? waiting = lists.Requests.FirstOrDefault(request => request.Key == key && request.SelfActivation && request.Waiting);

            // Only the newest activation counts: an older one still marked granted was overtaken.
            PimRequest? newest = lists.Requests.FirstOrDefault(request => request.Key == key && request.SelfActivation);
            rows.Add(new Standing(key, named.Role, named.Scope, named.RoleId, named.Place, canActivate, holding, waiting)
            {
                InProgress = holding is null && newest is not null && newest.InProgress(now) ? newest : null,
            });
        }

        return rows;
    }

    /// <summary>Sorts roles by a first key, then a second, keeping the service's order between equals.</summary>
    public static IReadOnlyList<PimAssignment> Sort(IEnumerable<PimAssignment> roles, Func<PimAssignment, string> first, Func<PimAssignment, string> then) =>
        [.. roles.OrderBy(first, StringComparer.Ordinal).ThenBy(then, StringComparer.Ordinal)];

    /// <summary>Sorts requests newest first, those with no date last, keeping the service's order between equals.</summary>
    public static IReadOnlyList<PimRequest> Newest(IEnumerable<PimRequest> requests) =>
        [.. requests.OrderBy(request => request.Created is null ? 1 : 0).ThenByDescending(request => request.Created)];

    /// <summary>Keeps the first item of each id. An item with no id is kept, or, when not, counts as one more id.</summary>
    public static IEnumerable<JsonElement> FirstOfEachId(IEnumerable<JsonElement> items, bool keepWithoutId)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (JsonElement item in items)
        {
            string id = JsonFields.Text(item, "id");
            if ((id.Length == 0 && keepWithoutId) || seen.Add(id))
            {
                yield return item;
            }
        }
    }

    /// <summary>Gives text in lower case, for sorting.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in lower case.</returns>
#pragma warning disable CA1308 // Sorting by lower case is what the other ldo tools do; upper case orders an underscore differently.
    public static string Lower(string text) => text.ToLowerInvariant();
#pragma warning restore CA1308
}
