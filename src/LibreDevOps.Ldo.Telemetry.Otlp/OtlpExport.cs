using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace LibreDevOps.Ldo.Telemetry.Otlp;

/// <summary>
/// Sends spans to an OpenTelemetry collector over OTLP (HTTP and protobuf). It filters nothing: what must stay on the
/// machine is never written on a span to begin with, and the service is described by its name and version only,
/// never the machine's name or the person's.
/// </summary>
public static class OtlpExport
{
    /// <summary>The path a collector takes traces on, added to an address given with none.</summary>
    public const string TracesPath = "v1/traces";

    /// <summary>The longest one batch waits on the collector, so a collector that has gone cannot hold up closing the app.</summary>
    public static readonly TimeSpan SendLimit = TimeSpan.FromSeconds(3);

    /// <summary>Starts sending the named sources' spans.</summary>
    /// <param name="collector">The collector's address; its traces path is added when it has no path.</param>
    /// <param name="service">The app's name.</param>
    /// <param name="version">The app's version.</param>
    /// <param name="sources">The names of the sources to send.</param>
    /// <returns>What stops it: disposing it sends what is waiting, then stops.</returns>
    public static IDisposable Start(Uri collector, string service, string version, IReadOnlyList<string> sources)
    {
        ArgumentNullException.ThrowIfNull(collector);
        ArgumentException.ThrowIfNullOrWhiteSpace(service);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentNullException.ThrowIfNull(sources);
        return Sdk.CreateTracerProviderBuilder()
            .SetResourceBuilder(ResourceBuilder.CreateEmpty().AddService(service, serviceVersion: version, autoGenerateServiceInstanceId: false))
            .AddSource([.. sources])
            .AddOtlpExporter(options =>
            {
                options.Endpoint = TracesAddress(collector);
                options.Protocol = OtlpExportProtocol.HttpProtobuf;
                options.TimeoutMilliseconds = (int)SendLimit.TotalMilliseconds;
            })
            .Build();
    }

    /// <summary>Where the traces go: the address as given, or with the traces path added when it has none.</summary>
    /// <param name="collector">The collector's address.</param>
    /// <returns>The traces address.</returns>
    public static Uri TracesAddress(Uri collector)
    {
        ArgumentNullException.ThrowIfNull(collector);
        return collector.AbsolutePath == "/" ? new Uri(collector, TracesPath) : collector;
    }
}
