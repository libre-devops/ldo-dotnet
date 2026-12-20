using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraFieldTests
{
    [TestMethod]
    [DataRow(true, false, true)]
    [DataRow(true, true, false)]
    [DataRow(false, false, false)]
    public void A_field_is_needed_when_it_is_required_and_jira_has_no_default_for_it(bool required, bool hasDefault, bool needed) =>
        Assert.AreEqual(needed, new JiraField("customfield_10001", "Team", required, hasDefault, "team", []).Needed);
}
