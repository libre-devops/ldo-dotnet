using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.Core.Tests.Tracing;

[TestClass]
public sealed class CoreTelemetryTests
{
    [TestMethod]
    public void Every_source_of_spans_is_named_once() =>
        Assert.AreEqual(
            string.Join(' ', ApiClient.SourceName, RunbookRunner.SourceName, ChangeRunner.SourceName),
            string.Join(' ', CoreTelemetry.Sources.Distinct()));
}
