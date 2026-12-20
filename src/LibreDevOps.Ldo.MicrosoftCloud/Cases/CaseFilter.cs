namespace LibreDevOps.Ldo.MicrosoftCloud.Cases;

/// <summary>Which open cases a cases check lists.</summary>
public enum CaseFilter
{
    /// <summary>Those overdue or due within a day: by their due date, or by a service level breached, at risk or breaching within a day.</summary>
    Overdue,

    /// <summary>Those nobody owns.</summary>
    Unassigned,

    /// <summary>Every one.</summary>
    AllOpen,
}
