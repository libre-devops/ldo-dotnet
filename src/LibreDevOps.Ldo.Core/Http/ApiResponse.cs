using System.Text.Json;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>A service's answer that was taken.</summary>
/// <param name="Status">The HTTP status.</param>
/// <param name="Body">
/// The answer: always a JSON object, and an empty one when the service sent nothing and that was
/// allowed. A request that takes its answer as it comes (<see cref="ReadRequest.AnswerAsIs" />) gets
/// JSON of any shape here, and an empty object when the answer isn't JSON.
/// </param>
/// <param name="RequestId">The service's id for the request, for a support case.</param>
/// <param name="Bytes">How long the answer was.</param>
public sealed record ApiResponse(int Status, JsonElement Body, string? RequestId, long Bytes)
{
    /// <summary>The answer's bytes when it isn't JSON, for a request that takes its answer as it comes; null otherwise.</summary>
    public ReadOnlyMemory<byte>? Raw { get; init; }
}
