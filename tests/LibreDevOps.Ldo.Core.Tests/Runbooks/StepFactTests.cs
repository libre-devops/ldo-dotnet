using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepFactTests
{
    private static readonly TextEntry Label = new("test.fact.issue", "issue", kind: TextKind.Label);

    // Only an address a browser may be given safely is ever a fact's link.
    [TestMethod]
    public void A_fact_leads_only_to_an_https_address_and_is_only_words_without_one()
    {
        Uri issue = new("https://contoso-demo.atlassian.net/browse/OPS-123");
        StepFact link = new(Label.With(), issue.AbsoluteUri) { Link = issue, LinkName = "OPS-123" };
        StepFact words = new(Label.With(), "OPS-123");

        Assert.AreEqual((issue, "OPS-123"), (link.Link, link.LinkName));
        Assert.AreEqual((null, null), (words.Link, words.LinkName));
        Assert.AreEqual(nameof(StepFact.Link), Assert.ThrowsExactly<ArgumentException>(() => new StepFact(Label.With(), "OPS-123") { Link = new Uri("http://contoso-demo.atlassian.net/browse/OPS-123") }).ParamName);
        Assert.ThrowsExactly<ArgumentException>(() => words with { Link = new Uri("javascript:alert(1)") });
    }
}
