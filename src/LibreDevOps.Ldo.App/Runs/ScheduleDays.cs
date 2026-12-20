namespace LibreDevOps.Ldo.App.Runs;

/// <summary>The days of the week a schedule runs on, Monday first, as many as are chosen.</summary>
[Flags]
public enum ScheduleDays
{
    /// <summary>No day: a schedule is never kept with none.</summary>
    None = 0,

    /// <summary>Monday.</summary>
    Monday = 1,

    /// <summary>Tuesday.</summary>
    Tuesday = 2,

    /// <summary>Wednesday.</summary>
    Wednesday = 4,

    /// <summary>Thursday.</summary>
    Thursday = 8,

    /// <summary>Friday.</summary>
    Friday = 16,

    /// <summary>Saturday.</summary>
    Saturday = 32,

    /// <summary>Sunday.</summary>
    Sunday = 64,

    /// <summary>Monday to Friday: what a new schedule starts with.</summary>
    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,

    /// <summary>Every day of the week: what the shift start of 0.4 ran on.</summary>
    EveryDay = Weekdays | Saturday | Sunday,
}
