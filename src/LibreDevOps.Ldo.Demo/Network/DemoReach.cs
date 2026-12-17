namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// What the made-up tenant's services answer the network test, which asks without a sign-in: each
/// answers as the real one does, Defender with the 401 that proves the way in.
/// </summary>
internal static class DemoReach
{
    /// <summary>Answers the network test's requests; null for anything else.</summary>
    /// <param name="method">The request's method.</param>
    /// <param name="url">Its address.</param>
    /// <returns>The answer, or null.</returns>
    public static DemoAnswer? Answer(HttpMethod method, Uri url) =>
        method != HttpMethod.Get ? null : (url.Host, url.AbsolutePath) switch
        {
            ("login.microsoftonline.com", "/common/v2.0/.well-known/openid-configuration") =>
                new DemoAnswer(200, /*lang=json,strict*/ """{"issuer": "https://login.microsoftonline.com/{tenantid}/v2.0", "token_endpoint": "https://login.microsoftonline.com/common/oauth2/v2.0/token"}"""),
            ("graph.microsoft.com", "/v1.0/") => new DemoAnswer(200, /*lang=json,strict*/ """{"@odata.context": "https://graph.microsoft.com/v1.0/$metadata", "value": []}"""),
            ("management.azure.com", "/metadata/endpoints") => new DemoAnswer(200, /*lang=json,strict*/ """{"cloudEndpoint": {}}"""),
            ("api.securitycenter.microsoft.com", "/api/") => new DemoAnswer(401, /*lang=json,strict*/ """{"error": {"code": "Unauthorized", "message": "Authorization has been denied for this request."}}"""),
            _ => null,
        };
}
