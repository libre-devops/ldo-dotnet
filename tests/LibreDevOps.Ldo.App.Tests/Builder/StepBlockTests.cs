using LibreDevOps.Ldo.App.Builder;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class StepBlockTests
{
    [TestMethod]
    public void The_steps_that_need_a_jira_site_are_the_three_jira_steps() =>
        Assert.AreEqual("jira-check jira jira-issue", string.Join(' ', StepBlock.All.Where(block => block.NeedsJira).Select(block => block.Kind)));
}
