using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraQueriesTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void Nothing_typed_is_the_issues_not_done_newest_change_first(string? typed) =>
        Assert.AreEqual("statusCategory != Done ORDER BY updated DESC", JiraQueries.Require(typed));

    [TestMethod]
    public void A_query_is_sent_as_typed_trimmed() =>
        Assert.AreEqual("assignee = currentUser() AND labels = \"a b\"", JiraQueries.Require("  assignee = currentUser() AND labels = \"a b\"  "));

    [TestMethod]
    [DataRow("project = OPS\r\nAND x")]
    [DataRow("project = OPS\tAND x")]
    [DataRow("project = OPS\u0000")]
    public void A_query_holding_a_control_character_is_refused_with_a_hint(string typed)
    {
        InputException bad = Assert.ThrowsExactly<InputException>(() => JiraQueries.Require(typed));

        Assert.AreEqual(("jira.query.control", "jira.query.hint"), (bad.Code, bad.Hint?.Code));
    }

    [TestMethod]
    [DataRow("ops", "project = OPS AND statusCategory != Done ORDER BY updated DESC")]
    [DataRow(" Soc_2 ", "project = SOC_2 AND statusCategory != Done ORDER BY updated DESC")]
    public void A_project_s_query_is_its_issues_not_done(string project, string expected) =>
        Assert.AreEqual(expected, JiraQueries.ForProject(project));

    [TestMethod]
    [DataRow("")]
    [DataRow("2OPS")]
    [DataRow("OPS OR project = SOC")]
    [DataRow("OPS-1")]
    [DataRow("O\"PS")]
    public void Text_that_is_not_a_project_key_never_goes_into_a_query(string project)
    {
        InputException bad = Assert.ThrowsExactly<InputException>(() => JiraQueries.ForProject(project));

        Assert.AreEqual(("jira.project.key.bad", "jira.project.key.bad.hint"), (bad.Code, bad.Hint?.Code));
    }

    [TestMethod]
    public void A_project_that_is_null_is_a_mistake() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => JiraQueries.ForProject(null!));

    [TestMethod]
    public void A_project_key_is_given_in_capitals() =>
        Assert.AreEqual("SOC_2", JiraQueries.RequireProject(" soc_2 "));
}
