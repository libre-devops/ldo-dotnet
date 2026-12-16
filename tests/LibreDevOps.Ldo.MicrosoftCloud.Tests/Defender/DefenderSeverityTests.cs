using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class DefenderSeverityTests
{
    [TestMethod]
    [DataRow("Informational", 0)]
    [DataRow("low", 1)]
    [DataRow(" Medium ", 2)]
    [DataRow("HIGH", 3)]
    [DataRow("Critical", 4)]
    [DataRow("UnSpecified", -1)]
    [DataRow("", -1)]
    [DataRow(null, -1)]
    public void Severities_rank_from_informational_to_critical_and_one_not_known_below_them(string? severity, int rank) =>
        Assert.AreEqual(rank, DefenderSeverity.Rank(severity));
}
