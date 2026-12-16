using System.Buffers;
using System.Globalization;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Builds the request a change sends: the same code for the preview and the send, so what is shown is what goes.</summary>
internal static class PimBodies
{
    private const string EntraRequests = "/v1.0/roleManagement/directory/roleAssignmentScheduleRequests";
    private const string GroupRequests = "/v1.0/identityGovernance/privilegedAccess/group/assignmentScheduleRequests";

    /// <summary>Builds the request. The start is the moment it is sent; null writes a marker, for a preview.</summary>
    /// <param name="change">The change.</param>
    /// <param name="start">When it is sent, or null.</param>
    /// <param name="requestName">The new request's name, for Azure: a fresh GUID each time.</param>
    public static WriteRequest Build(PimChange change, DateTimeOffset? start, Guid requestName)
    {
        Standing role = change.Standing ?? throw new ArgumentException("Only a planned change is sent.", nameof(change));
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            switch (change.Role.Area)
            {
                case PimArea.Entra:
                    Entra(json, change, role, start);
                    break;
                case PimArea.Groups:
                    Group(json, change, role, start);
                    break;
                case PimArea.Azure:
                    Azure(json, change, role, start);
                    break;
                default:
                    throw new ArgumentException("Not a PIM area.", nameof(change));
            }

            json.WriteEndObject();
        }

        return change.Role.Area switch
        {
            PimArea.Entra => new WriteRequest(HttpMethod.Post, EntraRequests, EntraRequests, buffer.WrittenMemory),
            PimArea.Groups => new WriteRequest(HttpMethod.Post, GroupRequests, GroupRequests, buffer.WrittenMemory),
            PimArea.Azure => new WriteRequest(
                HttpMethod.Put,
                "{scope}/providers/Microsoft.Authorization/roleAssignmentScheduleRequests/{name}",
                $"{AzureScopes.Check(role.Place)}/providers/Microsoft.Authorization/roleAssignmentScheduleRequests/{requestName:D}",
                buffer.WrittenMemory,
                query: [new("api-version", "2020-10-01")]),
            _ => throw new ArgumentException("Not a PIM area.", nameof(change)),
        };
    }

    private static void Entra(Utf8JsonWriter json, PimChange change, Standing role, DateTimeOffset? start)
    {
        json.WriteString("action", Activating(change) ? "selfActivate" : "selfDeactivate");
        json.WriteString("principalId", change.PrincipalId);
        json.WriteString("roleDefinitionId", role.RoleId);
        json.WriteString("directoryScopeId", role.Place);
        Activation(json, change, start, "AfterDuration");
    }

    private static void Group(Utf8JsonWriter json, PimChange change, Standing role, DateTimeOffset? start)
    {
        json.WriteString("accessId", role.RoleId);
        json.WriteString("principalId", change.PrincipalId);
        json.WriteString("groupId", role.Place);
        json.WriteString("action", Activating(change) ? "selfActivate" : "selfDeactivate");

        // Microsoft's own example for groups writes the type with a small a.
        Activation(json, change, start, "afterDuration");
    }

    private static void Azure(Utf8JsonWriter json, PimChange change, Standing role, DateTimeOffset? start)
    {
        json.WriteStartObject("properties");
        json.WriteString("principalId", change.PrincipalId);
        json.WriteString("roleDefinitionId", role.RoleId);
        json.WriteString("requestType", Activating(change) ? "SelfActivate" : "SelfDeactivate");
        json.WriteString("linkedRoleEligibilityScheduleId", change.LinkedEligibilityId);
        Activation(json, change, start, "AfterDuration");

        // An eligibility given with a condition is activated with it.
        if (Activating(change) && !string.IsNullOrEmpty(role.Eligible?.Condition))
        {
            json.WriteString("condition", role.Eligible.Condition);
            json.WriteString("conditionVersion", role.Eligible.ConditionVersion ?? string.Empty);
        }

        json.WriteEndObject();
    }

    // A deactivation carries no reason, schedule or ticket.
    private static void Activation(Utf8JsonWriter json, PimChange change, DateTimeOffset? start, string expirationType)
    {
        if (!Activating(change))
        {
            return;
        }

        json.WriteString("justification", change.Reason);
        json.WriteStartObject("scheduleInfo");
        json.WriteString("startDateTime", start is { } when ? when.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture) : CloudTexts.PimSetWhenSent.With().ToString());
        json.WriteStartObject("expiration");
        json.WriteString("type", expirationType);
        json.WriteString("duration", Durations.ToIso(change.Duration ?? TimeSpan.Zero));
        json.WriteEndObject();
        json.WriteEndObject();
        if (change.Ticket is not null)
        {
            json.WriteStartObject("ticketInfo");
            json.WriteString("ticketNumber", change.Ticket);
            if (change.TicketSystem is not null)
            {
                json.WriteString("ticketSystem", change.TicketSystem);
            }

            json.WriteEndObject();
        }
    }

    private static bool Activating(PimChange change) => change.Action == PimAction.Activate;
}
