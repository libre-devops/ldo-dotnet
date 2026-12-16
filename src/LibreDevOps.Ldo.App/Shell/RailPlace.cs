namespace LibreDevOps.Ldo.App.Shell;

/// <summary>Where a page sits on the rail.</summary>
public enum RailPlace
{
    /// <summary>The app's own pages for the day's work: incidents, devices, hunting and the rest.</summary>
    Workspace,

    /// <summary>A runbook the team's settings file gives.</summary>
    TeamRunbook,

    /// <summary>The My runbooks page, where the person makes their own: the head of their runbooks.</summary>
    OwnRunbooks,

    /// <summary>A runbook the person made.</summary>
    OwnRunbook,

    /// <summary>The app itself: the setup check, diagnostics and settings, at the bottom.</summary>
    App,
}
