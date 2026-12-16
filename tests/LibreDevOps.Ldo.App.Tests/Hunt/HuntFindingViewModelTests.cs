using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class HuntFindingViewModelTests
{
    [TestMethod]
    public void It_says_where_the_finding_is_and_what_is_wrong()
    {
        KqlFinding finding = KqlLinter.Check("Devices\n| where Name == \"web01")[0];

        HuntFindingViewModel row = new(finding);

        Assert.AreEqual("kql.literal.open", row.Code);
        Assert.AreEqual(AppTexts.HuntPosition.Format(new TextValue("line", 2), new TextValue("column", 17)), row.Position);
        Assert.AreEqual(finding.What.ToString(), row.Message);
        Assert.AreEqual(finding.Start, row.Start);
        Assert.AreEqual(finding.Length, row.Length);
        Assert.IsTrue(row.IsError);
    }
}
