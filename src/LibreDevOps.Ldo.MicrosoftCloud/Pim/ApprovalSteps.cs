using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>One step of a request's approval, as read: where to record a decision, and where it stands.</summary>
/// <param name="Template">The step's path with its ids as names.</param>
/// <param name="Path">The step's path.</param>
/// <param name="AssignedToMe">Whether it waits on the signed-in person.</param>
/// <param name="Status">Where it stands, such as InProgress.</param>
/// <param name="ReviewResult">What was decided, such as NotReviewed.</param>
internal sealed record ApprovalStep(string Template, string Path, bool AssignedToMe, string Status, string ReviewResult)
{
    /// <summary>Whether it waits for a decision now.</summary>
    public bool InProgress => string.Equals(Status, "InProgress", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a decision is recorded on it.</summary>
    public bool Reviewed => ReviewResult.Length > 0 && !string.Equals(ReviewResult, "NotReviewed", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Reads the steps of a request's approval. Graph's approval has the request's own id and its
/// steps, in beta for Entra roles; Azure's is named by the request's approvalId, and its stages are
/// listed in a preview API. Every id that goes into a path is checked as a GUID first.
/// </summary>
internal sealed class ApprovalSteps(ApiClient resourceManager, ApiClient graph)
{
    public const string AzureApi = "2021-01-01-preview";
    private const string EntraApprovals = "/beta/roleManagement/directory/roleAssignmentApprovals";
    private const string GroupApprovals = "/beta/identityGovernance/privilegedAccess/group/assignmentApprovals";
    private const string AzureApprovals = "/providers/Microsoft.Authorization/roleAssignmentApprovals";

    /// <summary>The steps, or null when the request names no approval that can be read.</summary>
    public async Task<IReadOnlyList<ApprovalStep>?> ReadAsync(PimRequest request, CancellationToken cancellationToken)
    {
        return request.Key.Area switch
        {
            PimArea.Entra => await GraphAsync(EntraApprovals, request.Id, cancellationToken).ConfigureAwait(false),
            PimArea.Groups => await GraphAsync(GroupApprovals, request.Id, cancellationToken).ConfigureAwait(false),
            PimArea.Azure => await AzureAsync(request, cancellationToken).ConfigureAwait(false),
            _ => null,
        };
    }

    /// <summary>The approval's id from what Azure gives: a GUID, or a resource id that ends in one.</summary>
    public static string? AzureApprovalId(JsonElement raw)
    {
        string written = JsonFields.Text(JsonFields.Mapping(raw, "properties"), "approvalId").Trim();
        string last = written[(written.LastIndexOf('/') + 1)..];
        return Guids.IsGuid(last) ? Guids.Require(last, "an approval's id") : null;
    }

    private async Task<IReadOnlyList<ApprovalStep>?> GraphAsync(string collection, string requestId, CancellationToken cancellationToken)
    {
        if (!Guids.IsGuid(requestId))
        {
            return null;
        }

        string id = Guids.Require(requestId, "a request's id");
        ApiResponse approval = await graph.GetAsync(new ReadRequest($"{collection}/{{id}}", $"{collection}/{id}"), cancellationToken).ConfigureAwait(false);
        List<ApprovalStep> steps = [];
        foreach (JsonElement step in JsonFields.Items(approval.Body, "steps"))
        {
            string stepId = JsonFields.Text(step, "id");
            if (Guids.IsGuid(stepId))
            {
                string checkedId = Guids.Require(stepId, "a step's id");
                steps.Add(new ApprovalStep($"{collection}/{{id}}/steps/{{step}}", $"{collection}/{id}/steps/{checkedId}", JsonFields.Flag(step, "assignedToMe") == true, JsonFields.Text(step, "status"), JsonFields.Text(step, "reviewResult")));
            }
        }

        return steps;
    }

    private async Task<IReadOnlyList<ApprovalStep>?> AzureAsync(PimRequest request, CancellationToken cancellationToken)
    {
        if (AzureApprovalId(request.Raw) is not { } id)
        {
            return null;
        }

        string path = $"{AzureApprovals}/{id}/stages";
        PagedItems stages = await resourceManager.ListAsync(new ReadRequest($"{AzureApprovals}/{{id}}/stages", path, [new("api-version", AzureApi)]), "nextLink", cancellationToken).ConfigureAwait(false);
        List<ApprovalStep> steps = [];
        foreach (JsonElement stage in stages.Items)
        {
            string name = JsonFields.Text(stage, "name");
            JsonElement p = JsonFields.Mapping(stage, "properties");
            if (Guids.IsGuid(name))
            {
                string checkedName = Guids.Require(name, "a stage's id");
                steps.Add(new ApprovalStep($"{AzureApprovals}/{{id}}/stages/{{stage}}", $"{path}/{checkedName}", JsonFields.Flag(p, "assignedToMe") == true, JsonFields.Text(p, "status"), JsonFields.Text(p, "reviewResult")));
            }
        }

        return steps;
    }
}
