using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class StepBlockTests
{
    [TestMethod]
    public void The_steps_that_need_a_jira_site_are_the_three_jira_steps() =>
        Assert.AreEqual("jira-check jira jira-issue", string.Join(' ', StepBlock.All.Where(block => block.NeedsJira).Select(block => block.Kind)));

    // Said in the list of steps to add while the runbook runs on a profile that signs in with the Azure CLI.
    [TestMethod]
    public void The_steps_the_azure_clis_sign_in_cant_reach_all_of_say_so()
    {
        Assert.AreEqual("pim incidents approvals hunt cases pivot device-checks incident detections conditional-access pim-read", string.Join(' ', StepBlock.All.Where(block => block.HasAzureCliNote).Select(block => block.Kind)));
        Assert.AreEqual((AppTexts.ReachBlockHunt.Format(), string.Empty), (StepBlock.Of("hunt").AzureCliNote, StepBlock.Of("alerts").AzureCliNote));
    }
}
