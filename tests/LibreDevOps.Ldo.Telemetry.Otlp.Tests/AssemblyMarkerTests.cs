namespace LibreDevOps.Ldo.Telemetry.Otlp.Tests;

[TestClass]
public sealed class AssemblyMarkerTests
{
    [TestMethod]
    public void The_marker_names_its_assembly() =>
        Assert.AreEqual(AssemblyMarker.Name, typeof(AssemblyMarker).Assembly.GetName().Name);
}
