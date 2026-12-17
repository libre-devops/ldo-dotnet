namespace LibreDevOps.Ldo.App.Diagnostics;

/// <summary>Where a failure nothing else caught came from.</summary>
public enum CrashPlace
{
    /// <summary>The window's own thread: the app can carry on.</summary>
    Window,

    /// <summary>A task whose failure nothing waited for: the app carries on regardless.</summary>
    Task,

    /// <summary>Any other thread: the process closes after it.</summary>
    Process,
}
