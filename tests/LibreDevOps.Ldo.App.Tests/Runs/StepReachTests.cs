using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class StepReachTests
{
    // One step of every kind, PIM in each of its areas, and a hunt in Defender XDR and in a workspace.
    private const string Every = /*lang=json,strict*/ """
        {
          "every": {
            "name": "Every kind",
            "steps": [
              { "id": "sign-in", "kind": "sign-in" },
              { "id": "entra", "kind": "pim", "area": "entra", "role": "Security Reader", "reason": "Daily checks" },
              { "id": "groups", "kind": "pim", "area": "groups", "role": "SOC analysts", "reason": "Daily checks" },
              { "id": "azure", "kind": "pim", "area": "azure", "role": "Reader", "reason": "Daily checks" },
              { "id": "roles", "kind": "pim-read" },
              { "id": "xdr", "kind": "hunt", "query": "DeviceInfo | take 1" },
              { "id": "logs", "kind": "hunt", "query": "Heartbeat | take 1", "workspace": "bbbbbbbb-0000-0000-0000-00000000b002" },
              { "id": "queue", "kind": "incidents" },
              { "id": "alerts", "kind": "alerts" },
              { "id": "quiet", "kind": "devices", "older_than": "30d" },
              { "id": "secrets", "kind": "expiry" },
              { "id": "requests", "kind": "approvals" },
              { "id": "tables", "kind": "ingestion" },
              { "id": "posture", "kind": "defender-for-cloud" },
              { "id": "cases", "kind": "cases" },
              { "id": "seen", "kind": "pivot", "type": "user", "use": [{ "step": "queue", "column": "Users", "as": "queue_Users" }] },
              { "id": "checked", "kind": "device-checks", "devices": ["web01"] },
              { "id": "check", "kind": "jira-check" },
              { "id": "comment", "kind": "jira", "issue": "OPS-123", "after": ["queue"] },
              { "id": "raise", "kind": "jira-issue", "project": "SOC", "type": "Task", "name": "Daily checks", "after": ["alerts"] }
            ]
          }
        }
        """;

    // As each step's reader says when the Azure CLI's token is refused: Graph's hunting, incidents
    // and PIM for Entra roles and groups are never in it, cases only once an admin has consented them.
    // The approvals check still reads Azure roles.
    [TestMethod]
    public void On_an_azure_cli_profile_each_step_its_token_cant_reach_says_so_with_its_readers_own_hint()
    {
        RunbookSettings runbook = Runbook(Every);

        IReadOnlyDictionary<string, StepReach> reach = StepReach.Of(runbook, DemoTenant.CliProfile);

        Assert.AreEqual("entra:can't groups:can't roles:can't xdr:can't queue:can't requests:reads less cases:reads less seen:can't checked:reads less", Said(runbook, reach));
        Assert.AreEqual(new StepReach(true, AppTexts.ReachCantHunt.Format(), CloudTexts.HuntingHintScope.Format()), reach["xdr"]);
        Assert.AreEqual(new StepReach(true, AppTexts.ReachCant.Format(), CloudTexts.IncidentHintScope.Format()), reach["queue"]);
        Assert.AreEqual(new StepReach(true, AppTexts.ReachCant.Format(), CloudTexts.PimHintScopes.Format()), reach["entra"]);
        Assert.AreEqual(reach["entra"], reach["groups"]);
        Assert.AreEqual(reach["entra"], reach["roles"]);
        Assert.AreEqual(new StepReach(false, AppTexts.ReachApprovals.Format(), CloudTexts.PimHintScopes.Format()), reach["requests"]);
        Assert.AreEqual(new StepReach(false, AppTexts.ReachCases.Format(), CloudTexts.CasesHintScope.Format()), reach["cases"]);
        Assert.AreEqual(new StepReach(true, AppTexts.ReachCant.Format(), CloudTexts.HuntingHintScope.Format()), reach["seen"]);
        Assert.AreEqual(
            new StepReach(false, AppTexts.ReachDeviceChecks.Format(new TextValue("checks", "In Intune, Compliant, Antivirus up to date")), $"{CloudTexts.IntuneHintScope.Format()} {CloudTexts.HuntingHintScope.Format()}"),
            reach["checked"]);

        // A runbook's page says only that a step can't run: nothing on it changes the step.
        Assert.AreEqual((AppTexts.ReachBlockCant.Format(), AppTexts.ReachApprovals.Format()), (reach["xdr"].RunLine, reach["requests"].RunLine));
    }

    // Every service's alerts are read through Graph's security API, as incidents are: the Azure
    // CLI's token can't, and the run asks a token of Graph for them. Defender for Endpoint's alone
    // are read with its own token, which az login --scope gives.
    [TestMethod]
    public void Alerts_from_every_service_cant_run_on_an_azure_cli_profile_and_ask_graph_for_a_token()
    {
        RunbookSettings runbook = Runbook("""{"r":{"name":"R","steps":[{"id":"sign-in","kind":"sign-in"},{"id":"every","kind":"alerts","source":"all"},{"id":"endpoint","kind":"alerts"}]}}""");

        IReadOnlyDictionary<string, StepReach> reach = StepReach.Of(runbook, DemoTenant.CliProfile);

        Assert.AreEqual("every", string.Join(' ', reach.Keys));
        Assert.AreEqual(new StepReach(true, AppTexts.ReachCant.Format(), CloudTexts.AlertsAllHintScope.Format()), reach["every"]);
        Assert.IsEmpty(StepReach.Of(runbook, DemoTenant.Profile));
        Assert.AreEqual("Graph DefenderForEndpoint", Names(StepReach.ServicesOf(runbook, DemoTenant.CliProfile)));
    }

    // Entra ID and Defender for Endpoint take the Azure CLI's token; Intune and the antivirus hunt don't.
    [TestMethod]
    public void A_device_check_says_which_of_its_checks_the_azure_cli_cant_make_and_cant_run_when_it_makes_only_those()
    {
        RunbookSettings runbook = Runbook("""
            {"d":{"name":"D","steps":[
              {"id":"reached","kind":"device-checks","devices":["web01"],"checks":["entra","defender","active"]},
              {"id":"intune","kind":"device-checks","devices":["web01"],"checks":["intune","compliant"]},
              {"id":"antivirus","kind":"device-checks","devices":["web01"],"checks":["entra","antivirus"]}]}}
            """);

        IReadOnlyDictionary<string, StepReach> reach = StepReach.Of(runbook, DemoTenant.CliProfile);

        Assert.AreEqual("intune:can't antivirus:reads less", Said(runbook, reach));
        Assert.AreEqual(new StepReach(true, AppTexts.ReachCant.Format(), CloudTexts.IntuneHintScope.Format()), reach["intune"]);
        Assert.AreEqual(new StepReach(false, AppTexts.ReachDeviceChecks.Format(new TextValue("checks", "Antivirus up to date")), CloudTexts.HuntingHintScope.Format()), reach["antivirus"]);
        Assert.AreEqual("Graph DefenderForEndpoint", Names(StepReach.ServicesOf(runbook, DemoTenant.CliProfile)));
        Assert.AreEqual("DefenderForEndpoint", Names(StepReach.ServicesOf(Runbook("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks","devices":["web01"],"checks":["defender"]}]}}"""), DemoTenant.CliProfile)));
    }

    // Incidents and Conditional Access policies are never in the Azure CLI's token, cases and the
    // detection rules once an admin has consented them for the Azure CLI's app: those may run.
    [TestMethod]
    public void On_an_azure_cli_profile_reading_an_incident_or_conditional_access_cant_run_and_the_cases_and_detection_rules_checks_may()
    {
        RunbookSettings runbook = Runbook("""
            {"r":{"name":"R","inputs":[{"as":"incident","kind":"incident"}],"steps":[
              {"id":"case","kind":"incident","incident":"{incident}"},
              {"id":"rules","kind":"detections"},
              {"id":"policies","kind":"conditional-access"},
              {"id":"queue","kind":"cases"}]}}
            """);

        IReadOnlyDictionary<string, StepReach> reach = StepReach.Of(runbook, DemoTenant.CliProfile);

        Assert.AreEqual("case:can't rules:reads less policies:can't queue:reads less", Said(runbook, reach));
        Assert.AreEqual(new StepReach(false, AppTexts.ReachCases.Format(), CloudTexts.CasesHintScope.Format()), reach["queue"]);
        Assert.AreEqual(new StepReach(true, AppTexts.ReachCant.Format(), CloudTexts.IncidentHintScope.Format()), reach["case"]);
        Assert.AreEqual(new StepReach(false, AppTexts.ReachDetections.Format(), CloudTexts.DetectionsHintScope.Format()), reach["rules"]);
        Assert.AreEqual(new StepReach(true, AppTexts.ReachCant.Format(), CloudTexts.ConditionalAccessHintScope.Format()), reach["policies"]);
        Assert.AreEqual(AppTexts.ReachDetections.Format(), reach["rules"].RunLine);
        Assert.AreEqual("Graph", Names(StepReach.ServicesOf(runbook, DemoTenant.CliProfile)));
        Assert.IsEmpty(StepReach.Of(runbook, DemoTenant.Profile));
    }

    // A browser sign-in reaches what its app registration is given, which isn't known until asked.
    [TestMethod]
    public void On_a_profile_with_browser_sign_in_or_one_not_known_nothing_is_said_of_any_step()
    {
        RunbookSettings runbook = Runbook(Every);

        Assert.IsEmpty(StepReach.Of(runbook, DemoTenant.Profile));
        Assert.IsTrue(runbook.Steps.All(step => StepReach.Of(step, SignInMethod.Interactive) is null && StepReach.Of(step, null) is null));
    }

    // It stops at its Sign in step on any other profile, before anything else is asked.
    [TestMethod]
    public void A_runbook_set_to_another_profile_says_nothing_and_one_set_to_the_open_profile_is_judged_by_it()
    {
        const string Set = """{"set":{"name":"Set","steps":[{"id":"sign-in","kind":"sign-in","profile":"PROFILE"},{"id":"queue","kind":"incidents","after":["sign-in"]}]}}""";

        Assert.IsEmpty(StepReach.Of(Runbook(Set.Replace("PROFILE", DemoTenant.Profile.Name, StringComparison.Ordinal)), DemoTenant.CliProfile));
        Assert.IsEmpty(StepReach.Of(Runbook(Set.Replace("PROFILE", "CONTOSO-DEMO-CLI", StringComparison.Ordinal)), DemoTenant.CliProfile));
        Assert.AreEqual("queue", string.Join(' ', StepReach.Of(Runbook(Set.Replace("PROFILE", DemoTenant.CliProfile.Name, StringComparison.Ordinal)), DemoTenant.CliProfile).Keys));
    }

    [TestMethod]
    public void The_list_of_steps_to_add_says_what_the_azure_cli_cant_reach_of_each_kind_and_nothing_for_other_sign_ins()
    {
        string said = string.Join(" | ", StepBlock.All.Select(block => StepReach.OfBlock(block.Kind, SignInMethod.AzureCli) is { } note ? $"{block.Kind}: {note}" : null).OfType<string>());

        Assert.AreEqual(
            string.Join(
                " | ",
                $"pim: {AppTexts.ReachBlockPim.Format()}",
                $"incidents: {AppTexts.ReachBlockCant.Format()}",
                $"approvals: {AppTexts.ReachBlockApprovals.Format()}",
                $"hunt: {AppTexts.ReachBlockHunt.Format()}",
                $"cases: {AppTexts.ReachBlockConsent.Format()}",
                $"pivot: {AppTexts.ReachBlockCant.Format()}",
                $"device-checks: {AppTexts.ReachBlockDeviceChecks.Format()}",
                $"incident: {AppTexts.ReachBlockCant.Format()}",
                $"detections: {AppTexts.ReachBlockConsent.Format()}",
                $"conditional-access: {AppTexts.ReachBlockCant.Format()}",
                $"pim-read: {AppTexts.ReachBlockCant.Format()}"),
            said);
        Assert.IsTrue(StepBlock.All.All(block => StepReach.OfBlock(block.Kind, SignInMethod.Interactive) is null && StepReach.OfBlock(block.Kind, null) is null));
    }

    // The Sign in step asks for a token for each, so a service that needs the person is found as a
    // run starts. Key Vault only for a profile with vaults, Log Analytics only where a step has a workspace.
    [TestMethod]
    public void The_services_a_runbook_asks_a_token_for_are_named_once_each_in_the_order_its_steps_first_use_them()
    {
        RunbookSettings runbook = Runbook(Every);

        Assert.AreEqual("Graph ResourceManager LogAnalytics DefenderForEndpoint", Names(StepReach.ServicesOf(runbook, DemoTenant.CliProfile)));
        Assert.AreEqual("Graph ResourceManager LogAnalytics DefenderForEndpoint KeyVault", Names(StepReach.ServicesOf(runbook, DemoTenant.Profile)));
        Assert.AreEqual("ResourceManager", Names(StepReach.ServicesOf(Runbook("""{"r":{"name":"R","steps":[{"id":"sign-in","kind":"sign-in"},{"id":"azure","kind":"pim","area":"azure","role":"Reader","reason":"Checks"},{"id":"check","kind":"jira-check"}]}}"""), DemoTenant.CliProfile)));
        Assert.AreEqual("LogAnalytics", Names(StepReach.ServicesOf(Runbook("""{"r":{"name":"R","steps":[{"id":"elsewhere","kind":"ingestion","workspace":"bbbbbbbb-0000-0000-0000-00000000b002"}]}}"""), DemoTenant.CliProfile)));
    }

    // A step disabled on this device asks for nothing, so its service never needs a sign-in.
    [TestMethod]
    public void A_step_turned_off_asks_for_no_token()
    {
        RunbookSettings runbook = Runbook(Every);
        HashSet<string> off = [.. runbook.Steps.Select(step => step.Basics.Id).Where(id => id is not "alerts" and not "tables" and not "secrets")];

        Assert.AreEqual("DefenderForEndpoint Graph KeyVault LogAnalytics", Names(StepReach.ServicesOf(runbook, DemoTenant.Profile, off)));
        Assert.AreEqual("DefenderForEndpoint Graph", Names(StepReach.ServicesOf(runbook, DemoTenant.CliProfile, off)));
        Assert.IsEmpty(StepReach.ServicesOf(runbook, DemoTenant.Profile, new HashSet<string>(runbook.Steps.Select(step => step.Basics.Id))));
    }

    [TestMethod]
    public void A_runbook_and_a_profile_are_required()
    {
        RunbookSettings runbook = Runbook(Every);

        Assert.ThrowsExactly<ArgumentNullException>(() => StepReach.Of(null!, DemoTenant.Profile));
        Assert.ThrowsExactly<ArgumentNullException>(() => StepReach.Of(runbook, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => StepReach.ServicesOf(null!, DemoTenant.Profile));
        Assert.ThrowsExactly<ArgumentNullException>(() => StepReach.ServicesOf(runbook, null!));
    }

    private static RunbookSettings Runbook(string runbooks) => RunbookSettings.AllFrom(RunbookSettingsTests.File(runbooks)).Single();

    private static string Said(RunbookSettings runbook, IReadOnlyDictionary<string, StepReach> reach) => string.Join(
        ' ',
        runbook.Steps.Select(step => reach.TryGetValue(step.Basics.Id, out StepReach? said) ? $"{step.Basics.Id}:{(said.CantRun ? "can't" : "reads less")}" : null).OfType<string>());

    private static string Names(IReadOnlyList<CloudService> services) => string.Join(' ', services);
}
