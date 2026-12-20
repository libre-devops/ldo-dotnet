namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>How a person answered a manual check.</summary>
public enum ManualVerdict
{
    /// <summary>They made the check and found nothing to report: the step succeeds.</summary>
    Done,

    /// <summary>They made the check and found something, which their note says: the step succeeds with a warning.</summary>
    Found,

    /// <summary>They didn't make the check: the step ends not needed, and the steps after it run as if it had done its part.</summary>
    Skipped,
}
