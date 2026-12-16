using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

/// <summary>Runs KQL in one Log Analytics workspace, over any span of time.</summary>
public interface IWorkspaceQuery
{
    /// <summary>The workspace, as named.</summary>
    WorkspaceRef Workspace { get; }

    /// <summary>Runs a query over the span, counted back from now.</summary>
    /// <param name="query">The KQL.</param>
    /// <param name="span">How far back it may look.</param>
    /// <param name="cancellationToken">Stops waiting.</param>
    /// <returns>What came back.</returns>
    Task<HuntResult> QueryAsync(string query, TimeSpan span, CancellationToken cancellationToken);
}
