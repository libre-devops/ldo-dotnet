using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class IssuePagesTests
{
    private static readonly Uri Site = new("https://contoso-demo.atlassian.net");

    [TestMethod]
    [DataRow("OPS-123", "https://contoso-demo.atlassian.net/browse/OPS-123")]
    [DataRow(" ops-123 ", "https://contoso-demo.atlassian.net/browse/OPS-123")]
    public void An_issues_page_is_the_sites_browse_page_for_its_key_in_capitals(string key, string page) =>
        Assert.AreEqual(page, IssuePages.Of(Site, key)?.AbsoluteUri);

    // A key is checked before it goes into an address: whatever came back that is not one gives no page.
    [TestMethod]
    [DataRow("")]
    [DataRow("OPS")]
    [DataRow("OPS-0")]
    [DataRow("../admin")]
    [DataRow("OPS-1?next=https://evil.example")]
    [DataRow("OPS-1#top")]
    [DataRow("OPS-1/../../secure")]
    public void Anything_that_is_not_an_issue_key_gives_no_page_and_no_fact(string key)
    {
        Assert.IsNull(IssuePages.Of(Site, key));
        Assert.IsEmpty(IssuePages.LinkFact(Site, key));
    }

    [TestMethod]
    public void A_site_that_is_not_https_or_names_a_user_gives_no_page()
    {
        Assert.IsNull(IssuePages.Of(new Uri("http://contoso-demo.atlassian.net"), "OPS-123"));
        Assert.IsNull(IssuePages.Of(new Uri("https://avery.quinn@contoso-demo.atlassian.net"), "OPS-123"));
        Assert.IsEmpty(IssuePages.LinkFact(new Uri("http://contoso-demo.atlassian.net"), "OPS-123"));
        Assert.ThrowsExactly<ArgumentNullException>(() => IssuePages.Of(null!, "OPS-123"));
        Assert.ThrowsExactly<ArgumentNullException>(() => IssuePages.Of(Site, null!));
    }

    // The issue's page is a fact the step shows as a button named for the key, with its address as the value.
    [TestMethod]
    public void The_link_fact_is_the_pages_address_drawn_as_a_button_named_for_the_key()
    {
        StepFact fact = IssuePages.LinkFact(Site, "ops-123").Single();

        Assert.AreEqual((AtlassianTexts.StepLink.Id, "https://contoso-demo.atlassian.net/browse/OPS-123"), (fact.Label.Code, fact.Value));
        Assert.AreEqual((new Uri("https://contoso-demo.atlassian.net/browse/OPS-123"), "OPS-123"), (fact.Link, fact.LinkName));
    }
}
