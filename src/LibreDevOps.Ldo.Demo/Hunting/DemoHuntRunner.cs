using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.Demo.Hunting;

/// <summary>Answers a hunting query from the made-up tenant, after a wait, without the network.</summary>
/// <remarks>
/// Nothing is sent anywhere, and every device and account is invented. The answers are the ones
/// the made-up tenant's network gives the Graph runner.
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

        return DemoHunts.Result(query, clock.GetUtcNow());
    }
}
