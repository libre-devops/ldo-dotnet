using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.Demo.Hunting;

/// <summary>Answers a hunting query from the made-up tenant.</summary>
/// <remarks>
/// Nothing is sent anywhere, and every device and account is invented. The answer goes by the
/// table the query starts with; a query on any other table gets the sign-ins table.
/// </remarks>
/// <param name="clock">Tells the time, for the wait.</param>
/// <param name="delay">How long to wait before answering, so that a run can be watched.</param>
public sealed class DemoHuntRunner(TimeProvider clock, TimeSpan delay) : IHuntRunner
{
    /// <summary>A query to start the editor with. The answer's columns are the ones it asks for.</summary>
    public const string SampleQuery = """
        // Who signed in to the most devices in the last day?
        DeviceLogonEvents
        | where Timestamp > ago(1d)
        | where ActionType == "LogonSuccess"
        | summarize Logons = count(), Devices = dcount(DeviceName), LastSeen = max(Timestamp) by AccountName
        | top 10 by Logons desc
        """;

    private static readonly HuntResult Logons = new(
        ["AccountName", "Logons", "Devices", "LastSeen"],
        [
            ["a.fraser", "41", "3", "2026-01-12 08:14"],
            ["j.okafor", "17", "2", "2026-01-12 07:52"],
            ["svc-backup", "9", "9", "2026-01-12 03:00"],
            ["m.lindqvist", "4", "1", "2026-01-11 22:31"],
        ],
        TimeSpan.Zero);

    private static readonly Dictionary<string, HuntResult> ByTable = new(StringComparer.Ordinal)
    {
        ["DeviceTvmSoftwareVulnerabilities"] = new(
            ["DeviceName", "Missing"],
            [["LT-CON-0142", "41"], ["LT-CON-0087", "33"], ["WS-CON-0019", "27"]],
            TimeSpan.Zero),
        ["DeviceTvmSecureConfigurationAssessment"] = new(["DeviceName"], [], TimeSpan.Zero),
        ["DeviceEvents"] = new(
            ["Timestamp", "DeviceName", "AccountName"],
            [["2026-01-12 02:17", "LT-CON-0142", "t.nakamura"]],
            TimeSpan.Zero),
    };

    /// <summary>Makes a runner that answers at once.</summary>
    public DemoHuntRunner()
        : this(TimeProvider.System, TimeSpan.Zero)
    {
    }

    /// <inheritdoc />
    public async Task<HuntResult> RunAsync(string query, CancellationToken cancellationToken)
    {
        if (delay > TimeSpan.Zero)
        {
            await Task.Delay(delay, clock, cancellationToken).ConfigureAwait(false);
        }

        return Answer(query);
    }

    private static HuntResult Answer(string query)
    {
        foreach (KqlToken token in KqlTokenizer.Tokenize(query).Where(token => token.Kind == KqlTokenKind.Identifier))
        {
            // The first name in a query is its table.
            return ByTable.GetValueOrDefault(query.Substring(token.Start, token.Length), Logons);
        }

        return Logons;
    }
}
