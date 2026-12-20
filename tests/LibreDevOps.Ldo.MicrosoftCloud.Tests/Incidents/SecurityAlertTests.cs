using System.Text.Json;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class SecurityAlertTests
{
    // An alert listed on its own is read as an incident's alert is, with its category and incident.
    [TestMethod]
    public void An_alert_is_read_as_an_incidents_alert_with_its_category_and_incident()
    {
        using JsonDocument item = JsonDocument.Parse("""
            {"id": "ia1", "title": "Unfamiliar sign-in properties", "severity": "medium", "status": "new", "serviceSource": "azureAdIdentityProtection",
             "category": "InitialAccess", "incidentId": "4126", "createdDateTime": "2026-12-16T07:26:00Z",
             "evidence": [{"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"userPrincipalName": "riley.chen@contoso.example"}}]}
            """);

        SecurityAlert alert = SecurityAlert.Read(item.RootElement);

        Assert.AreEqual(("ia1", "Entra ID Protection", "InitialAccess", "4126"), (alert.Alert.Id, alert.Alert.SourceName, alert.Category, alert.IncidentId));
        Assert.AreEqual("riley.chen@contoso.example", alert.Alert.Users.Single());
    }

    // New and in progress are not resolved; resolved, and a status Graph has added since, are not open.
    [TestMethod]
    [DataRow("new", true)]
    [DataRow("inProgress", true)]
    [DataRow("resolved", false)]
    [DataRow("unknownFutureValue", false)]
    public void Only_a_new_alert_or_one_in_progress_is_open(string status, bool open)
    {
        using JsonDocument item = JsonDocument.Parse($$"""{"id": "a", "status": "{{status}}"}""");

        Assert.AreEqual(open, SecurityAlert.Read(item.RootElement).IsOpen);
    }
}
