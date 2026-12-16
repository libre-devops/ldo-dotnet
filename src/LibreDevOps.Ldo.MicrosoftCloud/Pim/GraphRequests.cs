using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Reads a PIM request as Graph writes it, for Entra roles and groups alike.</summary>
internal static class GraphRequests
{
    /// <summary>How Graph names the address of a list's next page.</summary>
    public const string NextLink = "@odata.nextLink";

    public static PimRequest Read(JsonElement item, RoleKey key, string role, string scope)
    {
        JsonElement schedule = JsonFields.Mapping(item, "scheduleInfo");
        JsonElement expiration = JsonFields.Mapping(schedule, "expiration");
        return new PimRequest(
            key,
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "action"),
            JsonFields.Text(item, "status"),
            role,
            scope,
            JsonFields.Text(item, "principalId"),
            string.Empty,
            JsonFields.Text(item, "justification"),
            JsonFields.When(item, "createdDateTime"),
            JsonFields.When(schedule, "startDateTime"),
            JsonFields.When(expiration, "endDateTime"),
            JsonFields.Text(expiration, "duration"),
            JsonFields.Text(JsonFields.Mapping(item, "ticketInfo"), "ticketNumber"),
            item.Clone());
    }
}
