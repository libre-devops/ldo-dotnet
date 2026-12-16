namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>Runs a hunting query and gives back its table.</summary>
/// <remarks>
/// The seam between the hunting page and whatever answers it. Demo mode answers from the made-up
/// tenant; the runner that sends the query to Defender XDR arrives with the HTTP client.
/// </remarks>
public interface IHuntRunner
{
    /// <summary>Runs a query.</summary>
    /// <param name="query">The KQL to run.</param>
    /// <param name="window">How far back it looks.</param>
    /// <param name="cancellationToken">Stops the wait for an answer.</param>
    /// <returns>The table the query gave.</returns>
    Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken);
}
