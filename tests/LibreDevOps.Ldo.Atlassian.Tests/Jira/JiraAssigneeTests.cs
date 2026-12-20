using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraAssigneeTests
{
    [TestMethod]
    public void Nobody_is_an_assignee_with_no_account() =>
        Assert.AreEqual((true, false), (JiraAssignee.Nobody.IsNobody, new JiraAssignee("712020:aaaaaaaa-0000-0000-0000-0000000000a1", "Avery Quinn").IsNobody));
}
