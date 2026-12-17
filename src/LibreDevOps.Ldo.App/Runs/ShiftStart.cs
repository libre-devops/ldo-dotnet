using System.Globalization;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// The runbook this computer runs, or offers, at the start of a shift: from a time of day, once a
/// day, while the app is open.
/// </summary>
/// <param name="Page">The runbook page's id, such as runs/windows-11-daily-checks; null when it is off.</param>
/// <param name="At">The time of day, in the person's own time, from which it is due.</param>
/// <param name="Done">The day it was last run or offered, in the person's own time; null before the first.</param>
public sealed record ShiftStart(string? Page, TimeOnly At, DateOnly? Done = null)
{
    private static readonly string[] Shapes = ["H:mm", "HH:mm"];

    /// <summary>The time offered until another is chosen.</summary>
    public static TimeOnly DefaultAt { get; } = new(8, 0);

    /// <summary>No runbook at the start of a shift.</summary>
    public static ShiftStart Off { get; } = new(null, DefaultAt);

    /// <summary>Whether a runbook is set.</summary>
    public bool IsOn => Page is not null;

    /// <summary>The time as a person writes it, such as 08:00.</summary>
    public string AtText => At.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>A time of day as typed, such as 8:00 or 08:30, or null when it is not one.</summary>
    /// <param name="text">What was typed.</param>
    /// <returns>The time, or null.</returns>
    public static TimeOnly? TimeOf(string? text) =>
        TimeOnly.TryParseExact(text?.Trim(), Shapes, CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly at) ? at : null;
}
