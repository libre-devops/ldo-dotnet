using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepTableTests
{
    private static readonly TextEntry Portal = new("test.table.portal", "Defender", kind: TextKind.Label);
    private static readonly Uri Incident = new("https://security.microsoft.com/incidents/7");

    // A row's page is the step's own, one for each row or none, and only an address a browser may
    // be given safely.
    [TestMethod]
    public void A_table_leads_each_row_to_a_page_or_none_and_refuses_any_other_count_or_an_unsafe_address()
    {
        StepTable table = new(["Id"], [["7"], ["8"]]) { Links = [Incident, null], LinksTo = Portal.With() };

        Assert.AreEqual((Incident, null), (table.Links[0], table.Links[1]));
        Assert.AreEqual("Defender", table.LinksTo?.ToString());
        Assert.IsEmpty(new StepTable(["Id"], [["7"]]).Links);
        Assert.IsEmpty(new StepTable(["Id"], [["7"]]) { Links = [] }.Links);
        Assert.ThrowsExactly<ArgumentException>(() => new StepTable(["Id"], [["7"], ["8"]]) { Links = [Incident] });
        Assert.ThrowsExactly<ArgumentException>(() => new StepTable(["Id"], [["7"]]) { Links = [new Uri("http://security.microsoft.com/incidents/7")] });
        Assert.ThrowsExactly<ArgumentNullException>(() => new StepTable(["Id"], [["7"]]) { Links = null! });
    }
}
