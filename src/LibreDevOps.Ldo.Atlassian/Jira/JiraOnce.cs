namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>When a runbook's step creates its issue, rather than leaving alone the one it created before.</summary>
public enum JiraOnce
{
    /// <summary>Once a day: the day is in the summary, and an issue it created that day is left alone whatever its status.</summary>
    PerDay,

    /// <summary>Only if none is open: an issue it created with the same summary that isn't done is left alone, and once it is done the next run creates another.</summary>
    WhileOpen,
}
