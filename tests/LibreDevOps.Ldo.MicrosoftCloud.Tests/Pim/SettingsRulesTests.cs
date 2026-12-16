using System.Text.Json;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class SettingsRulesTests
{
    private static readonly RoleKey Key = RoleKey.Of(PimArea.Entra, "d1", "/");

    [TestMethod]
    public void No_rules_ask_nothing() =>
        Assert.AreEqual("| False False False False | 0 |  |  | ", Shown(Read("[]")));

    [TestMethod]
    public void Only_the_json_value_true_asks_for_approval_and_a_context()
    {
        PimSettings settings = Read("""
            [{"id":"Approval_EndUser_Assignment","setting":{"isApprovalRequired":"true"}},
             {"id":"AuthenticationContext_EndUser_Assignment","isEnabled":"true","claimValue":"c1"}]
            """);

        Assert.IsFalse(settings.RequiresApproval);
        Assert.AreEqual(string.Empty, settings.AuthenticationContext);
    }

    [TestMethod]
    public void An_enabled_context_gives_its_claim_and_enabled_rules_are_compared_in_any_case()
    {
        PimSettings settings = Read("""
            [{"id":"AuthenticationContext_EndUser_Assignment","isEnabled":true,"claimValue":"c1"},
             {"id":"Enablement_EndUser_Assignment","enabledRules":["TICKETING","justification",5]}]
            """);

        Assert.AreEqual("c1", settings.AuthenticationContext);
        Assert.IsTrue(settings.RequiresTicket);
        Assert.IsTrue(settings.RequiresReason);
        Assert.IsFalse(settings.RequiresMfa);
    }

    [TestMethod]
    public void The_later_of_two_rules_with_one_id_is_read_and_kept_once_in_the_first_ones_place()
    {
        PimSettings settings = Read("""
            [{"id":"Expiration_EndUser_Assignment","maximumDuration":"PT1H"}, 7,
             {"id":"Other"},
             {"id":"Expiration_EndUser_Assignment","maximumDuration":"PT2H"}]
            """);

        Assert.AreEqual("PT2H", settings.MaxActivation);
        Assert.AreEqual("Expiration_EndUser_Assignment Other", string.Join(' ', settings.Rules.Select(rule => rule.GetProperty("id").GetString())));
    }

    [TestMethod]
    public void Approvers_are_named_by_the_best_field_they_have_and_one_with_none_is_left_out()
    {
        PimSettings settings = Read("""
            [{"id":"Approval_EndUser_Assignment","setting":{"isApprovalRequired":true,"approvalStages":[
              {"primaryApprovers":[{"description":"Leads","groupId":"g1"},{"description":null,"userId":"u1"},{"isBackup":true},{"id":"i1"}]},
              {"primaryApprovers":[{"groupId":"g2"}]}, 3]}}]
            """);

        Assert.AreEqual("Leads u1 i1 g2", string.Join(' ', settings.Approvers));
        Assert.IsTrue(settings.RequiresApproval);
    }

    [TestMethod]
    [DataRow("""{"id":"Expiration_Admin_Eligibility","isExpirationRequired":false,"maximumDuration":"P365D"}""", "permanent allowed")]
    [DataRow("""{"id":"Expiration_Admin_Eligibility","isExpirationRequired":true,"maximumDuration":"P365D"}""", "P365D")]
    [DataRow("""{"id":"Expiration_Admin_Eligibility","isExpirationRequired":true,"maximumDuration":""}""", "required")]
    [DataRow("""{"id":"Expiration_Admin_Eligibility"}""", "required")]
    [DataRow("""{"id":"Other"}""", "")]
    public void How_long_an_administrator_may_assign_for(string rule, string expiry) =>
        Assert.AreEqual(expiry, Read($"[{rule}]").EligibleExpiry);

    [TestMethod]
    public void A_maximum_that_is_not_a_duration_says_nothing_of_the_longest() =>
        Assert.IsNull(Read("""[{"id":"Expiration_EndUser_Assignment","maximumDuration":"P1M"}]""").Longest);

    private static PimSettings Read(string rules)
    {
        using JsonDocument document = JsonDocument.Parse(rules);
        return SettingsRules.Read(Key, [.. document.RootElement.EnumerateArray()]);
    }

    private static string Shown(PimSettings settings) =>
        $"{settings.MaxActivation}| {settings.RequiresMfa} {settings.RequiresReason} {settings.RequiresTicket} {settings.RequiresApproval} | {settings.Approvers.Count} | {settings.AuthenticationContext} | {settings.EligibleExpiry} | {settings.ActiveExpiry}";
}
