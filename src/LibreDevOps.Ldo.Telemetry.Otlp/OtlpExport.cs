using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace LibreDevOps.Ldo.Telemetry.Otlp;

/// <summary>
/// Sends spans and measurements to an OpenTelemetry collector over OTLP (HTTP and protobuf). It filters nothing: what
/// must stay on the machine is never written on a span or a measurement to begin with, and the service is described by
/// its name and version only, never the machine's name or the person's.
/// </summary>
public static class OtlpExport
{
    /// <summary>The path a collector takes traces on, after its address.</summary>
    public const string TracesPath = "v1/traces";

    /// <summary>The path a collector takes measurements on, after its address.</summary>
    public const string MetricsPath = "v1/metrics";

    /// <summary>The longest one batch waits on the collector, so a collector that has gone cannot hold up closing the app.</summary>
    public static readonly TimeSpan SendLimit = TimeSpan.FromSeconds(3);

    /// <summary>Starts sending the named sources' spans and the named meters' measurements.</summary>
    /// <param name="collector">The collector's address, as OTEL_EXPORTER_OTLP_ENDPOINT gives one: each signal's path is added to it.</param>
    /// <param name="service">The app's name.</param>
    /// <param name="version">The app's version.</param>
    /// <param name="sources">The names of the sources to send.</param>
    /// <param name="meters">The names of the meters to send.</param>
    /// <returns>What stops it: disposing it sends what is waiting, then stops.</returns>
    public static IDisposable Start(Uri collector, string service, string version, IReadOnlyList<string> sources, IReadOnlyList<string> meters)
    {
        ArgumentNullException.ThrowIfNull(collector);
        ArgumentException.ThrowIfNullOrWhiteSpace(service);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(meters);
        TracerProvider traces = Sdk.CreateTracerProviderBuilder()
            .SetResourceBuilder(Resource(service, version))
            .AddSource([.. sources])
            .AddOtlpExporter(options => Send(options, SignalAddress(collector, TracesPath)))
            .Build();
        MeterProvider measurements = Sdk.CreateMeterProviderBuilder()
            .SetResourceBuilder(Resource(service, version))
            .AddMeter([.. meters])
            .AddOtlpExporter(options => Send(options, SignalAddress(collector, MetricsPath)))
            .Build();
        return new Both(traces, measurements);
    }

    /// <summary>Where one signal goes: its path added to the collector's address.</summary>
    /// <param name="collector">The collector's address.</param>
    /// <param name="signal">The signal's path, such as <see cref="TracesPath" />.</param>
    /// <returns>The signal's address.</returns>
    public static Uri SignalAddress(Uri collector, string signal)
    {
        ArgumentNullException.ThrowIfNull(collector);
        ArgumentException.ThrowIfNullOrWhiteSpace(signal);
        string path = collector.AbsolutePath.EndsWith('/') ? collector.AbsolutePath : collector.AbsolutePath + "/";
        return new Uri(collector, path + signal);
    }

    private static ResourceBuilder Resource(string service, string version) =>
        ResourceBuilder.CreateEmpty().AddService(service, serviceVersion: version, autoGenerateServiceInstanceId: false);

    private static void Send(OtlpExporterOptions options, Uri address)
    {
        options.Endpoint = address;
        options.Protocol = OtlpExportProtocol.HttpProtobuf;
        options.TimeoutMilliseconds = (int)SendLimit.TotalMilliseconds;
    }

    // Spans first: a step's measurement is no use without the trace it came from.
    private sealed class Both(TracerProvider traces, MeterProvider measurements) : IDisposable
    {
        public void Dispose()
        {
            traces.Dispose();
            measurements.Dispose();
        }
    }
}
