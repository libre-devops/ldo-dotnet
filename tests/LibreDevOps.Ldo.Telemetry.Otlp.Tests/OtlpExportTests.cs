using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace LibreDevOps.Ldo.Telemetry.Otlp.Tests;

/// <summary>
/// No test here records a span or a measurement: only the listening is tested. The collector is port 9 on this
/// computer, which nothing answers, so even a final empty flush goes nowhere.
/// </summary>
[TestClass]
public sealed class OtlpExportTests
{
    private const string Heard = "LibreDevOps.Ldo.Tests.Otlp.Heard";
    private const string Unheard = "LibreDevOps.Ldo.Tests.Otlp.Unheard";
    private static readonly Uri Nowhere = new("http://127.0.0.1:9");

    [TestMethod]
    public void It_listens_to_the_sources_and_meters_named_while_it_runs_and_to_no_others()
    {
        using ActivitySource heard = new(Heard);
        using ActivitySource unheard = new(Unheard);
        using Meter heardMeter = new(Heard);
        using Meter unheardMeter = new(Unheard);
        Counter<long> counted = heardMeter.CreateCounter<long>("counted");
        Counter<long> uncounted = unheardMeter.CreateCounter<long>("uncounted");

        using (OtlpExport.Start(Nowhere, "ldo-dotnet", "1.2.3", [Heard], [Heard]))
        {
            Assert.AreEqual((true, false, true, false), (heard.HasListeners(), unheard.HasListeners(), counted.Enabled, uncounted.Enabled));
        }

        Assert.AreEqual((false, false), (heard.HasListeners(), counted.Enabled));
    }

    [TestMethod]
    [DataRow("http://localhost:4318", "http://localhost:4318/v1/traces", DisplayName = "no path")]
    [DataRow("http://localhost:4318/", "http://localhost:4318/v1/traces", DisplayName = "a bare slash")]
    [DataRow("https://collector.example/otlp", "https://collector.example/otlp/v1/traces", DisplayName = "a path of its own")]
    [DataRow("https://collector.example/otlp/", "https://collector.example/otlp/v1/traces", DisplayName = "a path ending in a slash")]
    public void Each_signals_path_is_added_to_the_collectors_address(string given, string used)
    {
        Assert.AreEqual(new Uri(used), OtlpExport.SignalAddress(new Uri(given), OtlpExport.TracesPath));
        Assert.AreEqual(new Uri(used.Replace("traces", "metrics", StringComparison.Ordinal)), OtlpExport.SignalAddress(new Uri(given), OtlpExport.MetricsPath));
    }

    [TestMethod]
    public void It_needs_everything_it_is_given()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => OtlpExport.Start(null!, "ldo-dotnet", "1.2.3", [], []));
        _ = Assert.ThrowsExactly<ArgumentException>(() => OtlpExport.Start(Nowhere, " ", "1.2.3", [], []));
        _ = Assert.ThrowsExactly<ArgumentException>(() => OtlpExport.Start(Nowhere, "ldo-dotnet", string.Empty, [], []));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => OtlpExport.Start(Nowhere, "ldo-dotnet", "1.2.3", null!, []));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => OtlpExport.Start(Nowhere, "ldo-dotnet", "1.2.3", [], null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => OtlpExport.SignalAddress(null!, OtlpExport.TracesPath));
        _ = Assert.ThrowsExactly<ArgumentException>(() => OtlpExport.SignalAddress(Nowhere, " "));
    }
}
