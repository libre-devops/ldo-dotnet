using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class IssueKeysTests
{
    [TestMethod]
    [DataRow("OPS-123", "OPS-123")]
    [DataRow(" ops-7 ", "OPS-7")]
    [DataRow("A2_B-10", "A2_B-10")]
    [DataRow("OPS-12\n", "OPS-12")]
    public void A_key_is_taken_in_capitals(string key, string taken) => Assert.AreEqual(taken, IssueKeys.Require(key));

    [TestMethod]
    [DataRow("OPS")]
    [DataRow("OPS-0")]
    [DataRow("1OPS-2")]
    [DataRow("OPS-12/../../myself")]
    [DataRow("OPS-12\nX")]
    [DataRow("OPS 12")]
    public void Anything_else_is_refused_before_it_reaches_a_path(string key) =>
        Assert.AreEqual("jira.issue.key.bad", Assert.ThrowsExactly<InputException>(() => IssueKeys.Require(key)).Code);
}
