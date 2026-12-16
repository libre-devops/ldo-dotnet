using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.Demo.Runbooks;

/// <summary>One of the made-up team's hunts.</summary>
/// <param name="Id">The id it is kept under.</param>
/// <param name="Name">Its name.</param>
/// <param name="Purpose">What it looks for.</param>
/// <param name="Query">The KQL.</param>
/// <param name="Runbook">The name of the runbook it is a step of, or null for one of the team's own.</param>
/// <param name="Window">How far back it looks.</param>
public sealed record DemoHunt(string Id, string Name, string Purpose, string Query, string? Runbook, HuntWindow Window = HuntWindow.LastMonth);
