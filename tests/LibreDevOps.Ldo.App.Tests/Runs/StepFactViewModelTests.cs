using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class StepFactViewModelTests
{
    private static readonly TextEntry Label = new("test.fact.label", "query");

    [TestMethod]
    public void It_shows_a_facts_label_and_value_and_whether_it_is_code()
    {
        StepFactViewModel code = new(new StepFact(Label.With(), "Devices | take 1", IsCode: true));
        StepFactViewModel plain = new(new StepFact(Label.With(), "SOC"));

        Assert.AreEqual("query", code.Label);
        Assert.AreEqual("Devices | take 1", code.Value);
        Assert.IsTrue(code.IsCode);
        Assert.IsFalse(plain.IsCode);
    }

    // A fact the step gave a page, such as the Jira issue it raised, is a button named for what it
    // opens that says it opens the browser; one that is only words has no button.
    [TestMethod]
    public void A_fact_that_leads_to_a_page_is_named_for_what_it_opens_and_says_it_opens_the_browser()
    {
        Uri issue = new("https://contoso-demo.atlassian.net/browse/OPS-123");
        StepFactViewModel link = new(new StepFact(Label.With(), issue.AbsoluteUri) { Link = issue, LinkName = "OPS-123" });
        StepFactViewModel unnamed = new(new StepFact(Label.With(), "OPS-124") { Link = new Uri("https://contoso-demo.atlassian.net/browse/OPS-124") });
        StepFactViewModel plain = new(new StepFact(Label.With(), "SOC"));

        Assert.AreEqual((issue, true, "OPS-123"), (link.Link, link.HasLink, link.LinkTarget));
        Assert.AreEqual(AppTexts.ResultsOpenLink.Format(new TextValue("name", "OPS-123")), link.LinkText);
        Assert.AreEqual(AppTexts.ResultsLeaves.Format(new TextValue("action", link.LinkText)), link.LinkName);
        Assert.AreEqual(AppTexts.ResultsOpenLink.Format(new TextValue("name", "OPS-124")), unnamed.LinkText, "With no name, the button names the value.");
        Assert.AreEqual((null, false, string.Empty, string.Empty), (plain.Link, plain.HasLink, plain.LinkText, plain.LinkName));
    }
}
