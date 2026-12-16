using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class DefenderApiTests
{
    [TestMethod]
    public void Each_operation_is_held_to_100_a_minute_and_1500_an_hour()
    {
        Pace pace = DefenderApi.Options(DefenderApi.PublicCloud, "ldo-dotnet/0.1.0").Pace;

        Assert.AreEqual("100 00:01:00 True, 1500 01:00:00 True", string.Join(", ", pace.Rules.Select(rule => $"{rule.Count} {rule.Per} {rule.EachOperation}")));
        Assert.IsTrue(pace.Rules.All(rule => rule.Covers("/api/machines")));
    }
}
