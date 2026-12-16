using System.Text.Json;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>A service's answer that was taken.</summary>
/// <param name="Status">The HTTP status.</param>
/// <param name="Body">The answer: always a JSON object, and an empty one when the service sent nothing and that was allowed.</param>
/// <param name="RequestId">The service's id for the request, for a support case.</param>
/// <param name="Bytes">How long the answer was.</param>
public sealed record ApiResponse(int Status, JsonElement Body, string? RequestId, long Bytes);
