using System.Buffers;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>
/// Runs a hunting query over the whole Defender XDR schema, through Microsoft Graph's
/// runHuntingQuery. It only reads: the POST asks a question and changes nothing, so it is sent
/// again after a failure like any read. The one exception is a query that has no answer after
/// <see cref="GraphApi.HuntTime" />: Defender may work on one for minutes, and may be working on
/// it still, so it fails saying so and is not asked twice.
/// </summary>
/// <param name="graph">A client for hunting through Microsoft Graph (<see cref="GraphApi.HuntingOptions" />), signed in with ThreatHunting.Read.All.</param>
/// <param name="clock">Tells the time, to say how long a query took.</param>
/// <param name="signIn">How the profile signs in, for the hint a refusal is given; the Azure CLI, the settings' own default, when not said.</param>
public sealed class GraphHuntRunner(ApiClient graph, TimeProvider clock, SignInMethod signIn = SignInMethod.AzureCli) : IHuntRunner
{
    private const string Path = "/v1.0/security/runHuntingQuery";

    /// <inheritdoc />
    /// <exception cref="InputException">The query is empty.</exception>
    /// <exception cref="ApiException">Graph refused it, or did not answer.</exception>
    public async Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new InputException(CloudTexts.HuntingEmpty.With());
        }

        long started = clock.GetTimestamp();
        ApiResponse answer;
        try
        {
            answer = await graph.GetAsync(ReadRequest.Post(Path, Path, Body(query, window)), cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException error) when (HuntTimeouts.IsOne(error))
        {
            throw HuntTimeouts.WithHint(error);
        }
        catch (ApiException error) when (NeedsScopeHint(error))
        {
            throw new ApiException(error.What, Refusals.ScopeHint(signIn, CloudTexts.HuntingHintScope, CloudTexts.HuntingHintScopeApp).With(), error)
            {
                Api = error.Api,
                Status = error.Status,
                ServiceCode = error.ServiceCode,
                RequestId = error.RequestId,
            };
        }

        return Read(answer.Body, clock.GetElapsedTime(started));
    }

    /// <summary>Reads Graph's answer: the columns from its schema, and each row's cells in that order.</summary>
    /// <param name="body">The answer.</param>
    /// <param name="took">How long the query took.</param>
    /// <returns>The result.</returns>
    internal static HuntResult Read(JsonElement body, TimeSpan took)
    {
        List<JsonElement> rows = [.. JsonFields.Items(body, "results").Where(row => row.ValueKind == JsonValueKind.Object)];
        List<JsonElement> schema = [.. JsonFields.Items(body, "schema").Where(column => JsonFields.Text(column, "name").Length > 0)];
        List<string> columns = [.. schema.Select(column => JsonFields.Text(column, "name"))];
        List<string> types = [.. schema.Select(column => JsonFields.Text(column, "type"))];
        if (columns.Count == 0)
        {
            // No schema: the columns in the order they were first seen, of types not known.
            columns = [.. rows.SelectMany(row => row.EnumerateObject().Select(property => property.Name)).Distinct(StringComparer.Ordinal)];
        }

        List<IReadOnlyList<string>> cells = [.. rows.Select(row => Cells(row, columns))];
        return new HuntResult(columns, cells, took) { ColumnTypes = types };
    }

    private static IReadOnlyList<string> Cells(JsonElement row, List<string> columns) => [.. columns.Select(column => JsonFields.Text(row, column))];

    // The general hint cannot know that hunting needs a permission of its own. Graph's own hint
    // for its code, a suspended service, and a demand for a stronger sign-in each say more.
    private static bool NeedsScopeHint(ApiException error) =>
        error.Status is 401 or 403
        && error.Challenge is null
        && error.Hint?.Code is not "http.hint.suspended"
        && !GraphApi.Hints.ContainsKey(error.ServiceCode ?? string.Empty);

    // The last 30 days is Graph's own default, so a body for it holds the query alone.
    private static byte[] Body(string query, HuntWindow window)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("Query", query);
            if (HuntWindows.Timespan(window) is { } timespan)
            {
                writer.WriteString("Timespan", timespan);
            }

            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }
}
