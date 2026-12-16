using System.Diagnostics;

namespace LibreDevOps.Ldo.Telemetry.Otlp.Tests;

/// <summary>No test here starts a span, so nothing is ever sent: only the listening is tested.</summary>
[TestClass]
public sealed class OtlpExportTests
{
    private const string Heard = "LibreDevOps.Ldo.Tests.Otlp.Heard";
    private const string Unheard = "LibreDevOps.Ldo.Tests.Otlp.Unheard";

    [TestMethod]
    public void It_listens_to_the_sources_named_while_it_runs_and_to_no_others()
    {
        using ActivitySource heard = new(Heard);
        using ActivitySource unheard = new(Unheard);

        using (OtlpExport.Start(new Uri("http://localhost:4318"), "ldo-dotnet", "1.2.3", [Heard]))
        {
            Assert.AreEqual((true, false), (heard.HasListeners(), unheard.HasListeners()));
        }

        Assert.IsFalse(heard.HasListeners());
    }

    [TestMethod]
    [DataRow("http://localhost:4318", "http://localhost:4318/v1/traces", DisplayName = "no path")]
    [DataRow("http://localhost:4318/", "http://localhost:4318/v1/traces", DisplayName = "a bare slash")]
    [DataRow("https://collector.example/otlp/v1/traces", "https://collector.example/otlp/v1/traces", DisplayName = "a path of its own")]
    public void The_traces_path_is_added_only_to_an_address_with_none(string given, string used) =>
        Assert.AreEqual(new Uri(used), OtlpExport.TracesAddress(new Uri(given)));

    [TestMethod]
    public void It_needs_everything_it_is_given()
    {
        Uri collector = new("http://localhost:4318");
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => OtlpExport.Start(null!, "ldo-dotnet", "1.2.3", []));
        _ = Assert.ThrowsExactly<ArgumentException>(() => OtlpExport.Start(collector, " ", "1.2.3", []));
        _ = Assert.ThrowsExactly<ArgumentException>(() => OtlpExport.Start(collector, "ldo-dotnet", string.Empty, []));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => OtlpExport.Start(collector, "ldo-dotnet", "1.2.3", null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => OtlpExport.TracesAddress(null!));
    }
}
