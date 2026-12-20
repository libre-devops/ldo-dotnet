using System.Buffers;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// Sends a planned incident change: a PATCH with only the fields that change, or a comment. Each
/// is sent once and never again on a timeout, as every change is: a comment sent twice would be
/// there twice.
/// </summary>
public sealed class IncidentSender : IChangeSender<IncidentChange>
{
    private const string Template = "/v1.0/security/incidents/{id}";
    private readonly ApiClient graph;
    private readonly SignInMethod signIn;

    internal IncidentSender(ApiClient graph, SignInMethod signIn = SignInMethod.AzureCli)
    {
        this.graph = graph;
        this.signIn = signIn;
    }

    /// <inheritdoc />
    public async Task<ChangeOutcome> SendOneAsync(IncidentChange change, WritePermit permit)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!change.IsComment && !change.ChangesFields)
        {
            throw new ArgumentException("Only a row that will change is sent.", nameof(change));
        }

        ArgumentNullException.ThrowIfNull(permit);

        string path = $"/v1.0/security/incidents/{IncidentReader.Id(change.Incident.Id)}";
        WriteRequest request = change.Comment is { } comment
            ? new WriteRequest(HttpMethod.Post, Template + "/comments", path + "/comments", CommentBody(comment), emptyAnswerAllowed: true)
            : new WriteRequest(HttpMethod.Patch, Template, path, Body(change), emptyAnswerAllowed: true);
        try
        {
            _ = await graph.WriteAsync(request, permit).ConfigureAwait(false);
        }
        catch (ApiException error) when (error is not AcceptedUnreadException)
        {
            return new ChangeOutcome(ChangeResult.Failed, null, Explained(error));
        }

        return new ChangeOutcome(ChangeResult.Changed, change.Incident.Id, null);
    }

    /// <summary>The PATCH's body: only the fields that change, in Graph's order.</summary>
    /// <param name="change">The row.</param>
    /// <returns>The JSON.</returns>
    internal static ReadOnlyMemory<byte> Body(IncidentChange change)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            if (change.Owner is { } owner)
            {
                if (owner.Length == 0)
                {
                    json.WriteNull("assignedTo");
                }
                else
                {
                    json.WriteString("assignedTo", owner);
                }
            }

            Write(json, "status", change.Status);
            Write(json, "classification", change.Classification);
            Write(json, "determination", change.Determination);
            Write(json, "resolvingComment", change.ResolvingComment);
            if (change.Tags is { } tags)
            {
                json.WriteStartArray("customTags");
                foreach (string tag in tags)
                {
                    json.WriteStringValue(tag);
                }

                json.WriteEndArray();
            }

            json.WriteEndObject();
        }

        return buffer.WrittenMemory;
    }

    private static ReadOnlyMemory<byte> CommentBody(string comment)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            json.WriteString("@odata.type", "microsoft.graph.security.alertComment");
            json.WriteString("comment", comment);
            json.WriteEndObject();
        }

        return buffer.WrittenMemory;
    }

    private static void Write(Utf8JsonWriter json, string name, string? value)
    {
        if (value is not null)
        {
            json.WriteString(name, value);
        }
    }

    // A refusal for want of a permission says which one changing an incident needs.
    private Problem Explained(ApiException error)
    {
        TextEntry hint = Refusals.ScopeHint(signIn, CloudTexts.IncidentHintWrite, CloudTexts.IncidentHintWriteApp);
        return error.Status is 401 or 403 && error.Challenge is null && error.Hint?.Code is not "http.hint.suspended" && !GraphApi.Hints.ContainsKey(error.ServiceCode ?? string.Empty)
            ? Problem.From(error) with { Hint = hint.Format(), HintCode = hint.Id }
            : Problem.From(error);
    }
}
