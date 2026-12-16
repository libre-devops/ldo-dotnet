using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>How far back a hunt looks: Graph's <c>Timespan</c>, counted back from now.</summary>
public enum HuntWindow
{
    /// <summary>The last 30 days: the service's own default, so nothing is sent for it.</summary>
    LastMonth,

    /// <summary>The last 7 days.</summary>
    LastWeek,

    /// <summary>The last 24 hours.</summary>
    LastDay,

    /// <summary>The last hour.</summary>
    LastHour,
}

/// <summary>What each window means: its length, and what Graph is sent for it.</summary>
public static class HuntWindows
{
    /// <summary>The windows, longest first.</summary>
    public static IReadOnlyList<HuntWindow> All { get; } = [HuntWindow.LastMonth, HuntWindow.LastWeek, HuntWindow.LastDay, HuntWindow.LastHour];

    /// <summary>The windows' names as a settings file gives them, longest first: 30d, 7d, 24h and 1h.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. All.Select(Name)];

    /// <summary>A window's name as a settings file gives it.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Its name: 30d, 7d, 24h or 1h.</returns>
    public static string Name(HuntWindow window) => window switch
    {
        HuntWindow.LastHour => "1h",
        HuntWindow.LastDay => "24h",
        HuntWindow.LastWeek => "7d",
        HuntWindow.LastMonth or _ => "30d",
    };

    /// <summary>The window a name stands for; the last 30 days for no name.</summary>
    /// <param name="name">30d, 7d, 24h or 1h, or null.</param>
    /// <returns>The window.</returns>
    /// <exception cref="ArgumentException">It is not one of the names.</exception>
    public static HuntWindow FromName(string? name)
    {
        if (name is null)
        {
            return HuntWindow.LastMonth;
        }

        foreach (HuntWindow window in All)
        {
            if (Name(window) == name)
            {
                return window;
            }
        }

        throw new ArgumentException($"{name} is not one of {string.Join(", ", Names)}.", nameof(name));
    }

    /// <summary>How far back a window looks, in words: "the last hour".</summary>
    /// <param name="window">The window.</param>
    /// <returns>The words.</returns>
    public static Phrase Span(HuntWindow window) => (window switch
    {
        HuntWindow.LastHour => CloudTexts.HuntingSpanHour,
        HuntWindow.LastDay => CloudTexts.HuntingSpanDay,
        HuntWindow.LastWeek => CloudTexts.HuntingSpanWeek,
        HuntWindow.LastMonth or _ => CloudTexts.HuntingSpanMonth,
    }).With();

    /// <summary>
    /// Graph's <c>Timespan</c> for the window, an ISO 8601 duration counted back from now; null for
    /// the last 30 days, which is what Graph looks back over when none is sent. When the query has a
    /// time filter of its own as well, Graph applies the shorter.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The duration, or null.</returns>
    public static string? Timespan(HuntWindow window) => window switch
    {
        HuntWindow.LastHour => "PT1H",
        HuntWindow.LastDay => "P1D",
        HuntWindow.LastWeek => "P7D",
        HuntWindow.LastMonth or _ => null,
    };

    /// <summary>How long the window is.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Its length.</returns>
    public static TimeSpan Length(HuntWindow window) => window switch
    {
        HuntWindow.LastHour => TimeSpan.FromHours(1),
        HuntWindow.LastDay => TimeSpan.FromDays(1),
        HuntWindow.LastWeek => TimeSpan.FromDays(7),
        HuntWindow.LastMonth or _ => TimeSpan.FromDays(30),
    };
}
