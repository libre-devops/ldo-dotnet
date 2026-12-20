using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Jira;

// The made-up site's people and its one workflow: who can be given issues in which project, and
// the moves each status has. Two people start with "Sam", one hides their email, and one can no
// longer sign in, so a search for a person shows each way it can go. An app can be given SOC's
// issues too, as Jira lists apps, for a list of people to leave out.
internal static class DemoJiraPeople
{
    public const string AveryId = "712020:aaaaaaaa-0000-0000-0000-0000000000a1";
    public const string SamId = "712020:aaaaaaaa-0000-0000-0000-0000000000a2";

    public static readonly DemoPerson[] All =
    [
        new(AveryId, "Avery Quinn", "avery.quinn@contoso.example", true, ["SOC", "OPS"]),
        new(SamId, "Sam Patel", "sam.patel@contoso.example", true, ["SOC"]),
        new("712020:aaaaaaaa-0000-0000-0000-0000000000a3", "Samira Khan", null, true, ["SOC"]),
        new("712020:aaaaaaaa-0000-0000-0000-0000000000a4", "Robin Shaw", "robin.shaw@contoso.example", true, ["SOC", "OPS"]),
        new("712020:aaaaaaaa-0000-0000-0000-0000000000a5", "Jordan Lee", "jordan.lee@contoso.example", true, ["OPS"]),
        new("712020:aaaaaaaa-0000-0000-0000-0000000000a6", "Casey Morgan", "casey.morgan@contoso.example", true, ["OPS"]),
        new("712020:aaaaaaaa-0000-0000-0000-0000000000a7", "Morgan Ellis", "morgan.ellis@contoso.example", false, ["SOC"]),
        new("557058:bbbbbbbb-0000-0000-0000-0000000000b1", "Automation for Jira", null, true, ["SOC"], "app"),
    ];

    // Each status's moves: its id, its name, the status it leads to, and whether its screen needs a resolution.
    private static readonly Dictionary<string, (string Id, string Name, string To, bool NeedsResolution)[]> Moves = new(StringComparer.Ordinal)
    {
        ["To Do"] = [("21", "Start work", "In Progress", false), ("41", "Close", "Done", false)],
        ["In Progress"] = [("31", "Send for review", "In Review", false), ("11", "Back to do", "To Do", false), ("41", "Close", "Done", false)],
        ["In Review"] = [("21", "Start work", "In Progress", false), ("51", "Approve", "Done", false), ("61", "Resolve with a reason", "Done", true)],
        ["Done"] = [("71", "Reopen", "To Do", false)],
    };

    public static DemoPerson? Named(string? name) => All.FirstOrDefault(person => person.Name == name);

    public static DemoPerson? WithId(string accountId) => All.FirstOrDefault(person => person.AccountId == accountId);

    // Those who can be given a project's issues, apps and all, as Jira lists them with no search.
    public static IEnumerable<DemoPerson> Assignable(string project) =>
        All.Where(person => person.Projects.Contains(project, StringComparer.Ordinal));

    // The people who can be given a project's issues whose name, a word of it, or email starts with what was typed.
    public static IEnumerable<DemoPerson> Assignable(string project, string query) =>
        All.Where(person => person.Projects.Contains(project, StringComparer.Ordinal)
            && person.AccountType == "atlassian"
            && (person.Name.Split(' ').Any(word => word.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                || person.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase)
                || (person.Email?.StartsWith(query, StringComparison.OrdinalIgnoreCase) ?? false)));

    public static (string Id, string Name, string To, bool NeedsResolution)[] From(string status) => Moves.GetValueOrDefault(status, []);

    public static string Category(string status) => status switch
    {
        "To Do" => "new",
        "Done" => "done",
        _ => "indeterminate",
    };

    public static JsonObject Json(DemoPerson person)
    {
        JsonObject json = new() { ["accountId"] = person.AccountId, ["accountType"] = person.AccountType, ["displayName"] = person.Name, ["active"] = person.Active };
        if (person.Email is not null)
        {
            json["emailAddress"] = person.Email;
        }

        return json;
    }

    public static JsonObject Json((string Id, string Name, string To, bool NeedsResolution) move)
    {
        JsonObject fields = new()
        {
            ["resolution"] = new JsonObject { ["required"] = move.To == "Done", ["hasDefaultValue"] = !move.NeedsResolution, ["name"] = "Resolution" },
        };
        return new JsonObject
        {
            ["id"] = move.Id,
            ["name"] = move.Name,
            ["to"] = new JsonObject { ["name"] = move.To, ["statusCategory"] = new JsonObject { ["key"] = Category(move.To) } },
            ["isAvailable"] = true,
            ["fields"] = fields,
        };
    }
}
