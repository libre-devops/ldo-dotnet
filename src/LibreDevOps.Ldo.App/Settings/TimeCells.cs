using System.Globalization;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// A table's cells as shown: one that holds a time in UTC as a service wrote it (such as
/// <c>2026-12-16T08:52:13.1234567Z</c>) is shown in the time zone chosen for times, to the second;
/// any other cell is shown as it is. What is copied, saved or sent keeps the cell as it was.
/// </summary>
public static class TimeCells
{
    private static readonly string[] Shapes = ["yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'"];

    /// <summary>A cell as shown.</summary>
    /// <param name="cell">The cell as it was given.</param>
    /// <param name="zone">The time zone times are shown in.</param>
    /// <returns>The time in that zone, or the cell as it is when it holds no time in UTC.</returns>
    public static string Shown(string cell, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(cell);
        ArgumentNullException.ThrowIfNull(zone);
        // Cheap tests first: most cells are not times.
        return cell.Length is >= 20 and <= 28 && cell[^1] == 'Z' && cell[10] == 'T'
            && DateTimeOffset.TryParseExact(cell, Shapes, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset at)
            ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            : cell;
    }
}
