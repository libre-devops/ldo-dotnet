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

    // The runbook for one device asks which at Run, and each of its hunts reads it by name.
    [TestMethod]
    public void The_person_has_a_runbook_that_asks_for_a_device_and_hunts_on_it()
    {
        JsonObject runbook = JsonNode.Parse(DemoRunbooks.SavedRunbooks())!["runbooks"]![DemoRunbooks.DeviceLookId]!.AsObject();
        JsonArray steps = runbook["steps"]!.AsArray();

        Assert.AreEqual("[{\"as\":\"device\",\"kind\":\"device\"}]", runbook["inputs"]!.ToJsonString());
        Assert.AreEqual("sign-in:sign-in fixes:hunt<sign-in processes:hunt<sign-in events:hunt<sign-in raise:jira-issue<fixes,processes,events", string.Join(' ', steps.Select(step => $"{step!["id"]}:{step["kind"]}{After(step)}")));
        Assert.AreEqual("""{"step":"fixes","found":"some"}""", steps[4]!["only_if"]!.ToJsonString());
        Assert.AreEqual("SOC", steps[4]!["project"]!.GetValue<string>());

        // Its issue has a summary and a description of its own that name the device, a priority and an assignee.
        Assert.AreEqual(
            """{"summary":"Missing security updates on {device}","description":["{device} is missing security updates.","Review the results below, then update or isolate the device."],"priority":"High","assignee":"712020:aaaaaaaa-0000-0000-0000-0000000000a2","assignee_name":"Sam Patel"}""",
            new JsonObject { ["summary"] = steps[4]!["summary"]!.DeepClone(), ["description"] = steps[4]!["description"]!.DeepClone(), ["priority"] = steps[4]!["priority"]!.DeepClone(), ["assignee"] = steps[4]!["assignee"]!.DeepClone(), ["assignee_name"] = steps[4]!["assignee_name"]!.DeepClone() }.ToJsonString());
        foreach (JsonNode? hunt in steps.Skip(1).Take(3))
        {
            string query = hunt!["query"]!.GetValue<string>();
            StringAssert.Contains(query, "| where DeviceName =~ device", StringComparison.Ordinal);
            Assert.IsEmpty(KqlLinter.Check(query), hunt["id"]!.GetValue<string>());
        }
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
