using System.Buffers;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// Records one decision on the step of an approval that waits on the person, once. Graph and
/// Resource Manager both take the decision and the reason as the body's top level.
/// </summary>
public sealed class DecisionSender : IChangeSender<DecisionChange>
{
    private readonly ApiClient resourceManager;
    private readonly ApiClient graph;
    private readonly SignInMethod signIn;

    internal DecisionSender(ApiClient resourceManager, ApiClient graph, SignInMethod signIn = SignInMethod.AzureCli)
    {
        this.resourceManager = resourceManager;
        this.graph = graph;
        this.signIn = signIn;
    }

    /// <inheritdoc />
    public async Task<ChangeOutcome> SendOneAsync(DecisionChange change, WritePermit permit)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(permit);
        if (change.StepPath.Length == 0)
        {
            throw new ArgumentException("Only a row that will change is sent.", nameof(change));
        }

        bool azure = change.Request.Key.Area == PimArea.Azure;
        WriteRequest request = new(
            HttpMethod.Patch,
            change.StepTemplate,
            change.StepPath,
            Body(change),
            emptyAnswerAllowed: true,
            query: azure ? [new("api-version", ApprovalSteps.AzureApi)] : null);
        try
        {
            _ = await (azure ? resourceManager : graph).WriteAsync(request, permit).ConfigureAwait(false);
        }
        catch (ApiException error) when (error is not AcceptedUnreadException)
        {
            Problem problem = error.Status == 409
                ? Problem.From(error) with { Hint = CloudTexts.DecisionConflictHint.With().ToString(), HintCode = CloudTexts.DecisionConflictHint.Id }
                : PimReader.AreaHint(change.Request.Key.Area, Problem.From(error), signIn);
            return new ChangeOutcome(ChangeResult.Failed, null, problem);
        }

        return new ChangeOutcome(ChangeResult.Changed, change.Decision == PimDecision.Approve ? "Approve" : "Deny", null);
    }

    private static ReadOnlyMemory<byte> Body(DecisionChange change)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            json.WriteString("reviewResult", change.Decision == PimDecision.Approve ? "Approve" : "Deny");
            json.WriteString("justification", change.Reason);
            json.WriteEndObject();
        }

        return buffer.WrittenMemory;
    }
}
