using System.Buffers;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>Which kind of name a Conditional Access policy's ids stand for.</summary>
public enum PolicyNameKind
{
    /// <summary>Users and groups.</summary>
    People,

    /// <summary>Directory roles.</summary>
    Roles,

    /// <summary>Apps.</summary>
    Apps,

    /// <summary>Named locations.</summary>
    Locations,
}

/// <summary>The names behind a policy's ids, and the kinds that could not be read.</summary>
/// <param name="Names">Each id's name, matched without regard to case.</param>
/// <param name="Unread">The kinds of name that could not be read, so their ids stay ids.</param>
public sealed record PolicyNames(IReadOnlyDictionary<string, string> Names, IReadOnlyList<PolicyNameKind> Unread)
{
    /// <summary>The name for an id, or the id itself when it has none.</summary>
    /// <param name="id">The id.</param>
    /// <returns>Its name, or it.</returns>
    public string Of(string id) => Names.TryGetValue(id, out string? name) ? name : id;
}

/// <summary>
/// Reads the tenant's Conditional Access policies, as <c>ldo entra ca-policies</c> does, and the
/// names behind the ids a policy holds: its users, groups, roles, apps and named locations. It
/// only reads. Names once read are kept, so choosing another policy reads only what is new.
/// </summary>
/// <param name="graph">Microsoft Graph.</param>
/// <param name="signIn">How the profile signs in, for the hint a refusal is given; the Azure CLI, the settings' own default, when not said.</param>
public sealed class ConditionalAccessReader(ApiClient graph, SignInMethod signIn = SignInMethod.AzureCli)
{
    private const string Policies = "/v1.0/identity/conditionalAccess/policies";
    private const string Locations = "/v1.0/identity/conditionalAccess/namedLocations";
    private const string Roles = "/v1.0/roleManagement/directory/roleDefinitions";
    private const string ByIds = "/v1.0/directoryObjects/getByIds";
    private const string Principals = "/v1.0/servicePrincipals";
    private const string NextLink = "@odata.nextLink";

    // getByIds takes 1,000 ids at once; Graph's in takes 15 values.
    private const int MostIds = 1000;
    private const int MostAppIds = 15;

    private readonly Dictionary<string, string> known = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<PolicyNameKind> listed = [];
    private readonly Lock gate = new();

    /// <summary>Every Conditional Access policy, by name.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The policies.</returns>
    public async Task<IReadOnlyList<ConditionalAccessPolicy>> PoliciesAsync(CancellationToken cancellationToken)
    {
        try
        {
            PagedItems read = await graph.ListAsync(new ReadRequest(Policies, Policies), NextLink, cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Select(ConditionalAccessPolicy.Read).OrderBy(policy => policy.Name, StringComparer.OrdinalIgnoreCase).ThenBy(policy => policy.Id, StringComparer.Ordinal)];
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, Refusals.ScopeHint(signIn, CloudTexts.ConditionalAccessHintScope, CloudTexts.ConditionalAccessHintScopeApp).With());
        }
    }

    /// <summary>
    /// The names behind a policy's ids. A kind that cannot be read is said, and its ids stay ids:
    /// a name is a help, so one refusal never hides the policy.
    /// </summary>
    /// <param name="policy">The policy.</param>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>The names.</returns>
    public async Task<PolicyNames> NamesAsync(ConditionalAccessPolicy policy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(policy);
        string[] people = Unknown(policy.Users, policy.Groups);
        string[] apps = Unknown(policy.Applications);
        List<Task<PolicyNameKind?>> reads = [];
        if (people.Length > 0)
        {
            reads.Add(ReadAsync(PolicyNameKind.People, token => PeopleAsync(people, token), cancellationToken));
        }

        if (apps.Length > 0)
        {
            reads.Add(ReadAsync(PolicyNameKind.Apps, token => AppsAsync(apps, token), cancellationToken));
        }

        if (Unknown(policy.Roles).Length > 0 && !Listed(PolicyNameKind.Roles))
        {
            reads.Add(ReadAsync(PolicyNameKind.Roles, RolesAsync, cancellationToken));
        }

        if (Unknown(policy.Locations).Length > 0 && !Listed(PolicyNameKind.Locations))
        {
            reads.Add(ReadAsync(PolicyNameKind.Locations, LocationsAsync, cancellationToken));
        }

        PolicyNameKind?[] unread = await Task.WhenAll(reads).ConfigureAwait(false);
        lock (gate)
        {
            return new PolicyNames(new Dictionary<string, string>(known, StringComparer.OrdinalIgnoreCase), [.. unread.OfType<PolicyNameKind>().Order()]);
        }
    }

    // Reads one kind of name, saying the kind when Graph would not give it.
    private async Task<PolicyNameKind?> ReadAsync(PolicyNameKind kind, Func<CancellationToken, Task<IEnumerable<KeyValuePair<string, string>>>> read, CancellationToken cancellationToken)
    {
        IEnumerable<KeyValuePair<string, string>> names;
        try
        {
            names = await read(cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException)
        {
            return kind;
        }

        lock (gate)
        {
            foreach ((string id, string name) in names.Where(pair => pair.Key.Length > 0 && pair.Value.Length > 0))
            {
                known[id] = name;
            }

            listed.Add(kind);
        }

        return null;
    }

    private async Task<IEnumerable<KeyValuePair<string, string>>> PeopleAsync(string[] ids, CancellationToken cancellationToken)
    {
        List<KeyValuePair<string, string>> found = [];
        foreach (string[] batch in ids.Chunk(MostIds))
        {
            ApiResponse answer = await graph.GetAsync(ReadRequest.Post(ByIds, ByIds, ByIdsBody(batch)), cancellationToken).ConfigureAwait(false);
            found.AddRange(JsonFields.Items(answer.Body, "value").Select(item => Pair(item, "id", JsonFields.Text(item, "displayName") is { Length: > 0 } name ? name : JsonFields.Text(item, "userPrincipalName"))));
        }

        return found;
    }

    // Apps are named by their app id, which getByIds does not take: their service principals are.
    private async Task<IEnumerable<KeyValuePair<string, string>>> AppsAsync(string[] ids, CancellationToken cancellationToken)
    {
        List<KeyValuePair<string, string>> found = [];
        foreach (string values in ids.Chunk(MostAppIds).Select(batch => string.Join(',', batch.Select(id => $"'{id}'"))))
        {
            ReadRequest request = new(Principals, Principals, [new("$filter", $"appId in ({values})"), new("$select", "appId,displayName")]);
            PagedItems read = await graph.ListAsync(request, NextLink, cancellationToken).ConfigureAwait(false);
            found.AddRange(read.Items.Select(item => Pair(item, "appId", JsonFields.Text(item, "displayName"))));
        }

        return found;
    }

    // A policy names a role by its template id, which for a built-in role is its definition's id.
    private async Task<IEnumerable<KeyValuePair<string, string>>> RolesAsync(CancellationToken cancellationToken)
    {
        PagedItems read = await graph.ListAsync(new ReadRequest(Roles, Roles, [new("$select", "id,displayName,templateId")]), NextLink, cancellationToken).ConfigureAwait(false);
        return read.Items.SelectMany(item => new[] { Pair(item, "templateId", JsonFields.Text(item, "displayName")), Pair(item, "id", JsonFields.Text(item, "displayName")) });
    }

    private async Task<IEnumerable<KeyValuePair<string, string>>> LocationsAsync(CancellationToken cancellationToken)
    {
        PagedItems read = await graph.ListAsync(new ReadRequest(Locations, Locations, [new("$select", "id,displayName")]), NextLink, cancellationToken).ConfigureAwait(false);
        return read.Items.Select(item => Pair(item, "id", JsonFields.Text(item, "displayName")));
    }

    private bool Listed(PolicyNameKind kind)
    {
        lock (gate)
        {
            return listed.Contains(kind);
        }
    }

    // The ids among the targets with no name yet: words such as All are left as they are.
    private string[] Unknown(params PolicyTargets[] targets)
    {
        lock (gate)
        {
            return [.. targets.SelectMany(target => target.Include.Concat(target.Exclude)).Where(Guids.IsGuid).Where(id => !known.ContainsKey(id)).Distinct(StringComparer.OrdinalIgnoreCase)];
        }
    }

    private static KeyValuePair<string, string> Pair(JsonElement item, string id, string name) => new(JsonFields.Text(item, id), name);

    private static byte[] ByIdsBody(string[] ids)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer))
        {
            writer.WriteStartObject();
            writer.WriteStartArray("ids");
            foreach (string id in ids)
            {
                writer.WriteStringValue(id);
            }

            writer.WriteEndArray();
            writer.WriteStartArray("types");
            writer.WriteStringValue("user");
            writer.WriteStringValue("group");
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }
}
