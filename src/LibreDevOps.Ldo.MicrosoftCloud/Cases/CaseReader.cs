using System.Text.Json;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Cases;

/// <summary>
/// Reads Defender XDR's cases through Microsoft Graph's case management, still in beta only, so
/// that is the version used: the cases, and a case's tasks and activity. It needs
/// CaseManagement.Read.All, and Graph has it in its global service only. Only reads.
/// </summary>
/// <param name="graph">Graph, for the signed-in person.</param>
/// <param name="cloud">The profile's cloud's name, for saying it has no case management.</param>
/// <param name="signIn">How the profile signs in, for the hint a refusal is given; the Azure CLI, the settings' own default, when not said.</param>
public sealed partial class CaseReader(ApiClient graph, string cloud, SignInMethod signIn = SignInMethod.AzureCli)
{
    private const string Cases = "/beta/security/caseManagement/cases";
    private const string NextLink = "@odata.nextLink";

    // Graph refuses more than 100 a page.
    private static readonly KeyValuePair<string, string>[] Page = [new("$top", "100")];

    /// <summary>Every case the sign-in can see, the latest changed first.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The cases.</returns>
    public async Task<IReadOnlyList<SecurityCase>> ListAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<JsonElement> items = await ReadAsync(new ReadRequest(Cases, Cases, Page), cancellationToken).ConfigureAwait(false);
        return [.. items.Select(item => Offered(SecurityCase.Read(item))).OrderByDescending(each => each.Modified ?? each.Created ?? DateTimeOffset.MinValue)];
    }

    /// <summary>A case's tasks, those still to do first, then by when they are due.</summary>
    /// <param name="caseId">The case's ID.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The tasks.</returns>
    public async Task<IReadOnlyList<CaseTask>> TasksAsync(string caseId, CancellationToken cancellationToken)
    {
        string path = $"{Cases}/{Id(caseId)}/tasks";
        IReadOnlyList<JsonElement> items = await ReadAsync(new ReadRequest(Cases + "/{caseId}/tasks", path), cancellationToken).ConfigureAwait(false);
        return [.. items.Select(CaseTask.Read).OrderBy(task => task.IsDone).ThenBy(task => task.Due ?? DateTimeOffset.MaxValue)];
    }

    /// <summary>A case's comments and audit log, the newest first.</summary>
    /// <param name="caseId">The case's ID.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>What happened on it.</returns>
    public async Task<IReadOnlyList<CaseActivity>> ActivityAsync(string caseId, CancellationToken cancellationToken)
    {
        string path = $"{Cases}/{Id(caseId)}/activities";
        IReadOnlyList<JsonElement> items = await ReadAsync(new ReadRequest(Cases + "/{caseId}/activities", path), cancellationToken).ConfigureAwait(false);
        return [.. items.Select(CaseActivity.Read).OrderByDescending(activity => activity.Created ?? DateTimeOffset.MinValue)];
    }

    /// <summary>A case's ID, once it is one: it goes into a path.</summary>
    /// <param name="id">The ID as given.</param>
    /// <returns>The ID.</returns>
    /// <exception cref="InputException">It is not one.</exception>
    public static string Id(string id) =>
        id is not null && CaseId().IsMatch(id) ? id : throw new InputException(CloudTexts.CaseIdBad.With(new TextValue("id", id ?? string.Empty)));

    // A case's incident page is offered to open only on the Defender portal's own host, as an
    // incident's is: cases are read in the public cloud alone, so its portal is the one.
    private static SecurityCase Offered(SecurityCase read) => read with { IncidentUrl = Cloud.Public.InDefenderPortal(read.IncidentUrl) };

    private async Task<IReadOnlyList<JsonElement>> ReadAsync(ReadRequest request, CancellationToken cancellationToken)
    {
        if (cloud != Cloud.Public.Name)
        {
            throw new ConfigException(CloudTexts.CasesNoCloud.With(new TextValue("cloud", cloud)), CloudTexts.CasesNoCloudHint.With());
        }

        try
        {
            PagedItems read = await graph.ListAsync(request, NextLink, cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Where(item => item.ValueKind == JsonValueKind.Object)];
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error) && !Graph.GraphApi.Hints.ContainsKey(error.ServiceCode ?? string.Empty))
        {
            throw Refusals.Explained(error, Refusals.ScopeHint(signIn, CloudTexts.CasesHintScope, CloudTexts.CasesHintScopeApp).With());
        }
    }

    // The IDs Graph gives cases are GUIDs; anything of letters, digits and hyphens is let through,
    // and nothing that could change the path. \z, since $ also matches before a last line break.
    [GeneratedRegex(@"\A[A-Za-z0-9-]{1,64}\z", RegexOptions.CultureInvariant)]
    private static partial Regex CaseId();
}
