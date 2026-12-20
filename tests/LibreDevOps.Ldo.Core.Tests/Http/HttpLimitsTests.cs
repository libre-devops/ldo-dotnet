using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class HttpLimitsTests
{
    [TestMethod]
    public void The_defaults_are_the_ones_the_other_ldo_tools_use()
    {
        HttpLimits limits = HttpLimits.Default;

        Assert.AreEqual(TimeSpan.FromSeconds(30), limits.AttemptTime);
        Assert.AreEqual(4, limits.MaxSends);
        Assert.AreEqual(TimeSpan.FromSeconds(1), limits.Backoff);
        Assert.AreEqual(TimeSpan.FromSeconds(30), limits.MaxBackoff);
        Assert.AreEqual(TimeSpan.FromSeconds(120), limits.MaxRetryAfter);
        Assert.AreEqual(1000, limits.MaxPages);
        Assert.IsTrue(limits.SendAgainAfterTimeout);
    }
}
