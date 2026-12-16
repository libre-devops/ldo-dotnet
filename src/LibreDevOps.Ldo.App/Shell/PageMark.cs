namespace LibreDevOps.Ldo.App.Shell;

/// <summary>What the dot beside a page's name in the rail says, at a glance.</summary>
public enum PageMark
{
    /// <summary>No dot: nothing to say.</summary>
    None,

    /// <summary>Something is under way.</summary>
    Busy,

    /// <summary>All is as it should be: today's checks ran and every step finished.</summary>
    Good,

    /// <summary>Something wants looking at, though nothing failed: a run stopped part way.</summary>
    Attention,

    /// <summary>Something failed.</summary>
    Problem,
}
