using System.Buffers;
using System.Text.Json;
using System.Xml;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

/// <summary>
/// Runs KQL in a Log Analytics (or Sentinel) workspace, through the query API. Access rests on
/// Azure roles on the workspace (Log Analytics Reader is enough), not on Graph permissions. The
/// workspace may be named any of its three ways; a resource id or a name is looked up once, the
/// first time a query runs. It only reads: the POST asks a question, so it is sent again after a
/// failure like any read, but for a query with no answer after <see cref="LogAnalyticsApi.QueryTime" />,
/// which may be running still and is not asked twice.
/// </summary>
/// <param name="logs">A client for the query API.</param>
/// <param name="workspace">The workspace, as named.</param>
/// <param name="finder">Looks its Workspace ID up from another name.</param>
/// <param name="clock">Tells the time, to say how long a query took.</param>
public sealed class LogAnalyticsHuntRunner(ApiClient logs, WorkspaceRef workspace, WorkspaceFinder finder, TimeProvider clock) : IHuntRunner, IWorkspaceQuery
{
    private const string Template = "/v1/workspaces/{id}/query";

    // Looked up once; a failed look-up is tried again on the next run.
    private string? workspaceId = workspace.Kind == WorkspaceNaming.WorkspaceId ? workspace.Value : null;

    /// <inheritdoc />
    public WorkspaceRef Workspace => workspace;

    /// <inheritdoc />
    /// <exception cref="InputException">The query is empty, or the name is used by more than one workspace.</exception>
    /// <exception cref="NotFoundException">No workspace has the name or resource id, or none the person can read.</exception>
    /// <exception cref="ApiException">The service refused it, or did not answer.</exception>
    public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken) =>
        QueryAsync(query, HuntWindows.Length(window), cancellationToken);

    /// <inheritdoc />
    /// <exception cref="InputException">The query is empty, or the name is used by more than one workspace.</exception>
    /// <exception cref="NotFoundException">No workspace has the name or resource id, or none the person can read.</exception>
    /// <exception cref="ApiException">The service refused it, or did not answer.</exception>
    public async Task<HuntResult> QueryAsync(string query, TimeSpan span, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new InputException(CloudTexts.HuntingEmpty.With());
        }

        string id = workspaceId ??= (await finder.FindAsync(workspace, cancellationToken).ConfigureAwait(false)).WorkspaceId;
        long started = clock.GetTimestamp();
        ApiResponse answer;
        try
        {
            answer = await logs.GetAsync(ReadRequest.Post(Template, $"/v1/workspaces/{id}/query", Body(query, span)), cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException error) when (HuntTimeouts.IsOne(error))
        {
            throw HuntTimeouts.WithHint(error);
        }
        catch (ApiException error) when (error.Status is 401 or 403 or 404 && error.Challenge is null)
        {
            throw new ApiException(error.What, error.Status == 404 ? CloudTexts.LogsHintNotFound.With() : CloudTexts.LogsHintAccess.With(), error)
            {
                Api = error.Api,
                Status = error.Status,
                ServiceCode = error.ServiceCode,
                RequestId = error.RequestId,
            };
        }

        return Read(answer.Body, clock.GetElapsedTime(started));
    }

    /// <summary>
    /// Reads the service's answer: its first table's columns and rows. An error beside a table is a
    /// partial result, kept with a warning; an error with no table fails.
    /// </summary>
    /// <param name="body">The answer.</param>
    /// <param name="took">How long the query took.</param>
    /// <returns>The result.</returns>
    /// <exception cref="ApiException">An error came back and no table.</exception>
    internal static HuntResult Read(JsonElement body, TimeSpan took)
    {
        JsonElement table = JsonFields.Items(body, "tables").FirstOrDefault(item => item.ValueKind == JsonValueKind.Object);
        JsonElement error = JsonFields.Mapping(body, "error");
        string problem = JsonFields.Text(error, "message") is { Length: > 0 } message ? message : JsonFields.Text(error, "code");
        if (table.ValueKind != JsonValueKind.Object)
        {
            return problem.Length > 0
                ? throw new ApiException(CloudTexts.LogsFailed.With(new TextValue("problem", problem))) { Api = LogAnalyticsApi.Name, ServiceCode = JsonFields.Text(error, "code") }
                : new HuntResult([], [], took);
        }

        List<JsonElement> columns = [.. JsonFields.Items(table, "columns").Where(column => column.ValueKind == JsonValueKind.Object)];
        List<IReadOnlyList<string>> rows = [.. JsonFields.Items(table, "rows").Where(row => row.ValueKind == JsonValueKind.Array).Select(row => Cells(row, columns.Count))];
        return new HuntResult([.. columns.Select(column => JsonFields.Text(column, "name"))], rows, took)
        {
            ColumnTypes = [.. columns.Select(column => JsonFields.Text(column, "type"))],
            Warnings = problem.Length > 0 ? [CloudTexts.LogsPartial.Format(new TextValue("problem", problem))] : [],
        };
    }

    // A row's cells as text, one to a column: text as it is, a number or true or false as written,
    // a dynamic value as its JSON, and nothing for null or a cell missing.
    private static string[] Cells(JsonElement row, int columns)
    {
        string[] cells = new string[columns];
        int index = 0;
        foreach (JsonElement cell in row.EnumerateArray())
        {
            if (index == columns)
            {
                break;
            }

            cells[index++] = cell.ValueKind switch
            {
                JsonValueKind.String => cell.GetString() ?? string.Empty,
                JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False or JsonValueKind.Object or JsonValueKind.Array or _ => cell.GetRawText(),
            };
        }

        for (; index < columns; index++)
        {
            cells[index] = string.Empty;
        }

        return cells;
    }

    // The span is always sent: unlike Graph, the query API has no default of its own to rely on.
    // XmlConvert writes it as ISO 8601 asks: P30D, PT1H.
    private static byte[] Body(string query, TimeSpan span)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("query", query);
            writer.WriteString("timespan", XmlConvert.ToString(span));
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }
}
