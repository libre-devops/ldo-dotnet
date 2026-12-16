namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// One kind of event on a device's timeline: the Advanced Hunting table that holds it, and the KQL
/// for the detail a person reads first (a command line, a connection, a path) and the account behind
/// it. Alerts are built apart, from AlertEvidence and AlertInfo, so have no table here.
/// </summary>
/// <param name="Key">Its name: process, network, file, registry, logon, image-load, other or alert.</param>
/// <param name="Table">The table, or null for alerts.</param>
/// <param name="Detail">The KQL for its detail.</param>
/// <param name="Account">The KQL for its account.</param>
public sealed record TimelineKind(string Key, string? Table, string Detail, string Account)
{
    /// <summary>Processes started.</summary>
    public static readonly TimelineKind Process = new(
        "process", "DeviceProcessEvents", "coalesce(ProcessCommandLine, FolderPath, FileName)", "coalesce(AccountName, InitiatingProcessAccountName)");

    /// <summary>Network connections.</summary>
    public static readonly TimelineKind Network = new(
        "network",
        "DeviceNetworkEvents",
        """iff(isempty(RemoteIP), strcat("listening on ", LocalIP, ":", LocalPort), strcat(RemoteIP, ":", RemotePort, iff(isempty(RemoteUrl), "", strcat(" ", RemoteUrl))))""",
        "InitiatingProcessAccountName");

    /// <summary>Files made, changed, renamed or removed.</summary>
    public static readonly TimelineKind File = new(
        "file", "DeviceFileEvents", "coalesce(FolderPath, FileName)", "coalesce(RequestAccountName, InitiatingProcessAccountName)");

    /// <summary>Registry keys and values changed.</summary>
    public static readonly TimelineKind Registry = new(
        "registry",
        "DeviceRegistryEvents",
        """strcat(RegistryKey, iff(isempty(RegistryValueName), "", strcat(" ", RegistryValueName, " = ", RegistryValueData)))""",
        "InitiatingProcessAccountName");

    /// <summary>Sign-ins to the device.</summary>
    public static readonly TimelineKind Logon = new(
        "logon", "DeviceLogonEvents", """strcat(LogonType, iff(isempty(RemoteIP), "", strcat(" from ", RemoteIP)))""", "AccountName");

    /// <summary>Libraries loaded.</summary>
    public static readonly TimelineKind ImageLoad = new(
        "image-load", "DeviceImageLoadEvents", "coalesce(FolderPath, FileName)", "InitiatingProcessAccountName");

    /// <summary>Every other device event.</summary>
    public static readonly TimelineKind Other = new(
        "other", "DeviceEvents", "coalesce(ProcessCommandLine, FolderPath, FileName, RemoteUrl, RemoteIP)", "coalesce(AccountName, InitiatingProcessAccountName)");

    /// <summary>Alerts raised on the device.</summary>
    public static readonly TimelineKind Alert = new("alert", null, string.Empty, string.Empty);

    /// <summary>Every kind, in the order the CLI gives them.</summary>
    public static IReadOnlyList<TimelineKind> All { get; } = [Process, Network, File, Registry, Logon, ImageLoad, Other, Alert];

    /// <summary>The kind a name stands for, or null.</summary>
    /// <param name="key">The name.</param>
    /// <returns>The kind, or null.</returns>
    public static TimelineKind? Named(string key) => All.FirstOrDefault(kind => string.Equals(kind.Key, key, StringComparison.OrdinalIgnoreCase));
}
