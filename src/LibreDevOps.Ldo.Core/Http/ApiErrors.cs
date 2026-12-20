using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>Reads a refusal into an error a person can act on: the service's code, its message on one line, and a hint.</summary>
internal static partial class ApiErrors
{
    private const int LongestMessage = 400;

    /// <summary>Makes the error for an answer that was not taken.</summary>
    public static ApiException From(ApiClientOptions options, HttpMethod method, Uri address, Answer answer)
    {
        Fields fields = Read(answer.Body);
        string message = Readable(fields.Message);
        if (message.Length == 0)
        {
            message = answer.Reason is { Length: > 0 } reason ? reason : CoreTexts.HttpNoReason.Format();
        }

        // A service can put its claims challenge in the message: it is kept on the error, never shown.
        message = Claims().Replace(message, "claims=[cut]");
        List<TextValue> values =
        [
            new("api", options.Name),
            new("method", method.Method),
            new("path", address.AbsolutePath),
            new("status", answer.Status),
            new("message", message),
        ];
        Phrase what;
        if (fields.Code is string code)
        {
            values.Add(new TextValue("code", code));
            what = CoreTexts.HttpRefusedCode.With([.. values]);
        }
        else
        {
            what = CoreTexts.HttpRefused.With([.. values]);
        }

        return new ApiException(what, Hint(options, answer, fields.Code, what.ToString()))
        {
            Api = options.Name,
            Status = answer.Status,
            ServiceCode = fields.Code,
            RequestId = fields.RequestId ?? answer.RequestId,
            Challenge = answer.Challenge,
            Location = answer.Location,
        };
    }

    /// <summary>Makes one readable line of a service's message: JSON inside it unwrapped, white space collapsed, kept short.</summary>
    /// <remarks>Some services put a JSON document in the message, and Intune nests two: up to three are unwrapped.</remarks>
    internal static string Readable(string? message)
    {
        string text = (message ?? string.Empty).Trim();
        List<string> codes = [];
        for (int depth = 0; depth < 3 && text.StartsWith('{'); depth++)
        {
            if (!TryUnwrap(text, codes, out text))
            {
                break;
            }
        }

        text = Spaces().Replace(text, " ").Trim();
        codes.Add(text);
        string joined = string.Join(": ", codes.Where(part => part.Length > 0));
        return joined.Length > LongestMessage ? joined[..(LongestMessage - 3)] + "..." : joined;
    }

    private static bool TryUnwrap(string text, List<string> codes, out string inner)
    {
        inner = text;
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            return false;
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if ((TextOf(root, "errorCode") ?? TextOf(root, "ErrorCode") ?? TextOf(root, "code")) is { Length: > 0 } code)
            {
                codes.Add(code);
            }

            inner = (TextOf(root, "message") ?? TextOf(root, "Message"))?.Trim() ?? string.Empty;
            return inner.Length > 0;
        }
    }

    /// <summary>Takes the code, the message and the request id out of an error body, in the shapes Graph, Resource Manager, Kusto and Atlassian use.</summary>
    internal static Fields Read(byte[] body)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Fields.None;
            }

            if (!root.TryGetProperty("error", out JsonElement error))
            {
                return Atlassian(root);
            }

            return error.ValueKind switch
            {
                JsonValueKind.Object when error.TryGetProperty("innererror", out JsonElement inner) && inner.ValueKind == JsonValueKind.Object => Deepest(error, inner),
                JsonValueKind.Object => new Fields(TextOf(error, "code"), TextOf(error, "message"), RequestIdOf(error)),
                JsonValueKind.String => new Fields(error.GetString(), FirstLine(TextOf(root, "error_description")), null),
                JsonValueKind.Undefined or JsonValueKind.Array or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null => Fields.None,
                _ => Fields.None,
            };
        }
        catch (JsonException)
        {
            return Fields.None;
        }
    }

    // Atlassian says what is wrong in a list, and what is wrong with each field by its name. It has
    // no codes, so a hint goes by status.
    private static Fields Atlassian(JsonElement root)
    {
        List<string> said = [];
        if (root.TryGetProperty("errorMessages", out JsonElement messages) && messages.ValueKind == JsonValueKind.Array)
        {
            said.AddRange(messages.EnumerateArray().Where(message => message.ValueKind == JsonValueKind.String).Select(message => message.GetString()!.Trim()));
        }

        if (root.TryGetProperty("errors", out JsonElement fields) && fields.ValueKind == JsonValueKind.Object)
        {
            said.AddRange(fields.EnumerateObject().Where(field => field.Value.ValueKind == JsonValueKind.String).Select(field => $"{field.Name}: {field.Value.GetString()!.Trim()}"));
        }

        string joined = string.Join("; ", said.Where(text => text.Length > 0));
        return joined.Length > 0 ? new Fields(null, joined, null) : Fields.None;
    }

    // Kusto and Log Analytics nest the real error, and say where in the query it is. Key Vault nests a code
    // alone (ForbiddenByRbac): then the outer error's first line says what happened, the rest being who and where.
    private static Fields Deepest(JsonElement error, JsonElement inner)
    {
        while (inner.TryGetProperty("innererror", out JsonElement deeper) && deeper.ValueKind == JsonValueKind.Object)
        {
            inner = deeper;
        }

        string? message = TextOf(inner, "message") ?? FirstLine(TextOf(error, "message"));
        if (TextOf(inner, "@message") is string full && Place().Match(full) is { Success: true } place)
        {
            message += $" (line {place.Groups[1].Value}, position {place.Groups[2].Value})";
        }

        return new Fields(TextOf(inner, "code"), message, null);
    }

    private static string? RequestIdOf(JsonElement error) =>
        error.TryGetProperty("innerError", out JsonElement inner) && inner.ValueKind == JsonValueKind.Object ? TextOf(inner, "request-id") : null;

    private static string? TextOf(JsonElement item, string name) =>
        item.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? FirstLine(string? text) => text?.Split('\n')[0].Trim();

    private static Phrase? Hint(ApiClientOptions options, Answer answer, string? code, string text)
    {
        if (answer.Challenge is not null)
        {
            return CoreTexts.HintClaims.With();
        }

        if (code is not null && options.HintsByCode.TryGetValue(code, out TextEntry? byCode))
        {
            return byCode.With();
        }

        if (options.HintsByCode.TryGetValue("HTTP " + answer.Status.ToString(System.Globalization.CultureInfo.InvariantCulture), out TextEntry? byStatus))
        {
            return byStatus.With();
        }

        return General(answer.Status, text);
    }

    private static Phrase? General(int status, string text) => status switch
    {
        (int)HttpStatusCode.Forbidden when Has(text, "suspended") => CoreTexts.HintSuspended.With(),
        (int)HttpStatusCode.Forbidden when Has(text, "client address is not authorized") => CoreTexts.HintFirewall.With(),
        (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.Forbidden when Has(text, "forbidden") || Has(text, "permission") => CoreTexts.HintPermission.With(),
        (int)HttpStatusCode.Unauthorized => CoreTexts.HintToken.With(),
        (int)HttpStatusCode.Forbidden => CoreTexts.HintRole.With(),
        _ => null,
    };

    private static bool Has(string text, string part) => text.Contains(part, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\[line:position=(\d+):(\d+)\]")]
    private static partial Regex Place();

    [GeneratedRegex(@"claims=(""[^""]*""|\S+)")]
    private static partial Regex Claims();

    /// <summary>What an error body said.</summary>
    internal sealed record Fields(string? Code, string? Message, string? RequestId)
    {
        public static Fields None { get; } = new(null, null, null);
    }
}
