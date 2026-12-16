using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class AppTelemetryTests
{
    [TestMethod]
    public void The_pages_source_is_heard_with_every_one_of_the_engines() =>
        Assert.AreEqual(
            string.Join(' ', [.. CoreTelemetry.Sources, AppTelemetry.SourceName]),
            string.Join(' ', AppTelemetry.Sources.Distinct()));
}
