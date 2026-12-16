using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.Demo.Tests.Runbooks;

[TestClass]
public sealed class DemoRunbooksTests
{
    [TestMethod]
    public void The_person_has_the_daily_checks_saved_signing_in_then_activating_then_checking_side_by_side_then_recording()
    {
        JsonObject file = JsonNode.Parse(DemoRunbooks.SavedRunbooks())!.AsObject();
        JsonObject runbook = file["runbooks"]![DemoRunbooks.DailyChecksId]!.AsObject();
        JsonArray steps = runbook["steps"]!.AsArray();

        Assert.AreEqual((1, "Windows 11 daily checks"), (file["version"]!.GetValue<int>(), runbook["name"]!.GetValue<string>()));
        Assert.AreEqual(
            "sign-in:sign-in pim:pim<sign-in incidents:incidents<pim updates:hunt<pim protection:hunt<pim admins:hunt<pim jira:jira<incidents,updates,protection,admins",
            string.Join(' ', steps.Select(step => $"{step!["id"]}:{step["kind"]}{After(step)}")));
        Assert.AreEqual(DemoJiraSite.ChecksIssue, steps[^1]!["issue"]!.GetValue<string>());
        Assert.IsTrue(steps.All(step => step!["name"] is not null && step["purpose"] is not null));
    }

    [TestMethod]
    public void Every_hunt_the_team_has_passes_the_checks()
    {
        foreach (DemoHunt hunt in DemoRunbooks.Hunts)
        {
            Assert.IsEmpty(KqlLinter.Check(hunt.Query), hunt.Id);
        }
    }

    private static string After(JsonNode? step) =>
        step!["after"] is JsonArray after ? "<" + string.Join(',', after.Select(each => each!.GetValue<string>())) : string.Empty;
}
