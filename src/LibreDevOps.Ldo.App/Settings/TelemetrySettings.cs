using LibreDevOps.Ldo.Core.Settings;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>The settings file's telemetry section: where, if anywhere, the app sends its spans. Nothing is sent unless it says.</summary>
/// <param name="Otlp">An OpenTelemetry collector's address, or null to send nothing.</param>
public sealed record TelemetrySettings(Uri? Otlp)
{
    /// <summary>The section's name.</summary>
    public const string Section = "telemetry";

    private const string Shape = "a collector's address: https, or http to this computer only, with no name, password or query";

    /// <summary>Nothing sent.</summary>
    public static TelemetrySettings Off { get; } = new((Uri?)null);

    /// <summary>Reads the section.</summary>
    /// <param name="file">The settings file's top level.</param>
    /// <returns>The settings; <see cref="Off" /> when the section is not there.</returns>
    /// <exception cref="Core.Errors.ConfigException">The section has a key it does not know, or an address it cannot use.</exception>
    public static TelemetrySettings From(SettingsTable file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Table(Section) is not { } section)
        {
            return Off;
        }

        section.AllowOnly(["otlp"]);
        return section.Text("otlp") is { } written
            ? new TelemetrySettings(Collector(written) ?? throw section.Wrong("otlp", Shape))
            : Off;
    }

    // Spans go out in the clear over http, so only to this computer; a name, a password or a query
    // in the address would be a secret in the settings file, which never holds one.
    internal static Uri? Collector(string written)
    {
        if (!Uri.TryCreate(written.Trim(), UriKind.Absolute, out Uri? address))
        {
            return null;
        }

        bool secure = address.Scheme == Uri.UriSchemeHttps;
        bool local = address.Scheme == Uri.UriSchemeHttp && address.IsLoopback;
        return (secure || local) && address.UserInfo.Length == 0 && address.Query.Length == 0 && address.Fragment.Length == 0
            ? address
            : null;
    }
}
