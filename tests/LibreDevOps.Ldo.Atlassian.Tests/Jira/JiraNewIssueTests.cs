using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraNewIssueTests
{
    [TestMethod]
    [DataRow("me", true)]
    [DataRow("unassigned", true)]
    [DataRow("712020:aaaaaaaa-0000-0000-0000-0000000000a1", true)]
    [DataRow("5b10a2844c20165700ede21g", true)]
    [DataRow("someone@contoso.example", false)]
    [DataRow("Avery Quinn", false)]
    [DataRow("", false)]
    [DataRow(null, false)]
    public void An_assignee_is_me_unassigned_or_an_account_id(string? assignee, bool taken) =>
        Assert.AreEqual(taken, JiraNewIssue.IsAssignee(assignee));

    [TestMethod]
    public void An_account_id_is_up_to_128_characters() =>
        Assert.AreEqual((true, false), (JiraNewIssue.IsAccountId(new string('a', 128)), JiraNewIssue.IsAccountId(new string('a', 129))));

    [TestMethod]
    public void A_new_issue_is_once_a_day_and_left_to_the_project_unless_it_says() =>
        Assert.AreEqual((JiraOnce.PerDay, null, null), (new JiraNewIssue("SOC", "Task", "Daily", "Found", []).Once, new JiraNewIssue("SOC", "Task", "Daily", "Found", []).Priority, new JiraNewIssue("SOC", "Task", "Daily", "Found", []).Assignee));
}
