using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Detections;

/// <summary>
/// Reads Defender XDR's custom detection rules through Microsoft Graph, as
/// <c>ldo xdr detections list</c> does. The API, <c>security/rules/detectionRules</c>, is still in
/// beta only, so that is the version used. It needs CustomDetection.Read.All, which the Azure CLI's
/// sign-in never carries unless an admin consents it for the Azure CLI's own app. Only reads.
/// </summary>
/// <param name="graph">Graph, for the signed-in person.</param>
/// <param name="signIn">How the profile signs in, for the hint a refusal is given; the Azure CLI, the settings' own default, when not said.</param>
public sealed class DetectionRuleReader(ApiClient graph, SignInMethod signIn = SignInMethod.AzureCli)
{
    private const string Path = "/beta/security/rules/detectionRules";

    // By name, whatever the case, with the numbers in names in number order: web2 before web10.
    private static readonly StringComparer ByName = StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

    /// <summary>Reads every rule, following Graph's pages, by name.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The rules.</returns>
    /// <exception cref="ApiException">Graph refused, or did not answer: a refusal for want of the permission says which.</exception>
    public async Task<IReadOnlyList<DetectionRule>> ListAsync(CancellationToken cancellationToken)
    {
        try
        {
            PagedItems read = await graph.ListAsync(new ReadRequest(Path, Path, []), "@odata.nextLink", cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Where(item => item.ValueKind == JsonValueKind.Object).Select(item => DetectionRule.Read(JsonObject.Create(item)!)).OrderBy(rule => rule.DisplayName, ByName)];
        }
        catch (ApiException error) when (NeedsScopeHint(error))
        {
            throw new ApiException(error.What, Refusals.ScopeHint(signIn, CloudTexts.DetectionsHintScope, CloudTexts.DetectionsHintScopeApp).With(), error)
            {
                Api = error.Api,
                Status = error.Status,
                ServiceCode = error.ServiceCode,
                RequestId = error.RequestId,
            };
        }
    }

    // Graph's own hint for its code, a suspended service, and a demand for a stronger sign-in
    // each say more than the permission the rules need.
    private static bool NeedsScopeHint(ApiException error) =>
        error.Status is 401 or 403
        && error.Challenge is null
        && error.Hint?.Code is not "http.hint.suspended"
        && !GraphApi.Hints.ContainsKey(error.ServiceCode ?? string.Empty);
}
