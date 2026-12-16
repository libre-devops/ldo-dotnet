using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// Reads and writes how long a role is active for: as a person types it (8h, 1h 30m) or as PIM's
/// settings write it (PT8H, P1D). Only days, hours, minutes and seconds: never years or months.
/// </summary>
public static partial class Durations
{
    /// <summary>Reads a duration a person typed, the short way or as ISO 8601.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The duration, more than zero.</returns>
    /// <exception cref="InputException">A bare number, text that is not a duration, or a duration of nothing.</exception>
    public static TimeSpan Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        TextValue shown = new("text", text);
        string trimmed = text.Trim();
        if (trimmed.Length > 0 && trimmed.All(char.IsAsciiDigit))
        {
            throw new InputException(CloudTexts.PimDurationNoUnit.With(shown), CloudTexts.PimDurationHint.With());
        }

        if (TryParseIso(trimmed, out TimeSpan iso) && iso > TimeSpan.Zero)
        {
            return iso;
        }

        TimeSpan span = Short(trimmed) ?? throw new InputException(CloudTexts.PimDurationUnreadable.With(shown), CloudTexts.PimDurationHint.With());
        return span > TimeSpan.Zero ? span : throw new InputException(CloudTexts.PimDurationZero.With(shown), CloudTexts.PimDurationHint.With());
    }

    /// <summary>Reads a duration as ISO 8601, as PIM's settings write it. Zero counts.</summary>
    /// <param name="text">The text, such as PT8H.</param>
    /// <param name="span">The duration.</param>
    /// <returns>Whether it was one.</returns>
    public static bool TryParseIso(string? text, out TimeSpan span)
    {
        span = TimeSpan.Zero;
        Match match = Iso().Match(text?.Trim() ?? string.Empty);
        if (!match.Success || (!match.Groups[1].Success && !match.Groups[2].Success && !match.Groups[3].Success && !match.Groups[4].Success))
        {
            return false;
        }

        long[] seconds = [86400, 3600, 60, 1];
        TimeSpan? total = TimeSpan.Zero;
        for (int part = 0; part < 4; part++)
        {
            Group group = match.Groups[part + 1];
            total = group.Success ? Add(total, group.Value, seconds[part]) : total;
        }

        span = total ?? TimeSpan.Zero;
        return total is not null;
    }

    /// <summary>Writes a duration as PIM is sent it: hours and minutes only, so a day is PT24H.</summary>
    /// <param name="span">The duration, in whole minutes.</param>
    /// <returns>The text, such as PT1H30M.</returns>
    public static string ToIso(TimeSpan span)
    {
        long minutes = (long)span.TotalMinutes;
        long hours = minutes / 60;
        long rest = minutes % 60;
        StringBuilder text = new("PT");
        if (hours > 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"{hours}H");
        }

        if (rest > 0 || hours == 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"{rest}M");
        }

        return text.ToString();
    }

    /// <summary>Writes a duration the short way, for a person: 1d 2h, 1h 30m, 8h.</summary>
    /// <param name="span">The duration.</param>
    /// <returns>The text.</returns>
    public static string Compact(TimeSpan span)
    {
        List<string> parts = [];
        AddPart(parts, span.Days, "d");
        AddPart(parts, span.Hours, "h");
        AddPart(parts, span.Minutes, "m");
        AddPart(parts, span.Seconds, "s");
        return parts.Count > 0 ? string.Join(' ', parts) : "0m";
    }

    /// <summary>Shows a duration PIM wrote: the short way when it is one, a dash when there is none, else as written.</summary>
    /// <param name="iso">The text PIM wrote.</param>
    /// <returns>The text to show.</returns>
    public static string Show(string? iso) =>
        string.IsNullOrWhiteSpace(iso) ? "-" : TryParseIso(iso, out TimeSpan span) ? Compact(span) : iso;

    /// <summary>Writes a duration as the largest whole unit that divides it: 8h, 1d, 90m.</summary>
    /// <param name="span">The duration.</param>
    /// <returns>The text.</returns>
    public static string Largest(TimeSpan span)
    {
        long seconds = (long)span.TotalSeconds;
        (long Size, string Unit)[] units = [(86400, "d"), (3600, "h"), (60, "m")];
        foreach ((long size, string unit) in units)
        {
            if (seconds > 0 && seconds % size == 0)
            {
                return string.Create(CultureInfo.InvariantCulture, $"{seconds / size}{unit}");
            }
        }

        return string.Create(CultureInfo.InvariantCulture, $"{seconds}s");
    }

    // 8h, 30m, 1h30m and 1h 30m: number and unit pairs and nothing else. Null when it is not one.
    private static TimeSpan? Short(string text)
    {
#pragma warning disable CA1308 // Units are compared in lower case, as the other ldo tools do; the text is never shown changed.
        string squeezed = text.ToLowerInvariant().Replace(" ", string.Empty, StringComparison.Ordinal);
#pragma warning restore CA1308
        if (!ShortWhole().IsMatch(squeezed))
        {
            return null;
        }

        TimeSpan? total = TimeSpan.Zero;
        foreach (Match pair in ShortPair().Matches(squeezed))
        {
            long size = pair.Groups[2].Value switch
            {
                "d" => 86400,
                "h" => 3600,
                "m" => 60,
                _ => 1,
            };
            total = Add(total, pair.Groups[1].Value, size);
        }

        return total;
    }

    // A number too large for a TimeSpan makes the whole text not a duration.
    private static TimeSpan? Add(TimeSpan? total, string digits, long size)
    {
        if (total is null || !long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out long count) || count > TimeSpan.MaxValue.TotalSeconds / size)
        {
            return null;
        }

        double seconds = total.Value.TotalSeconds + ((double)count * size);
        return seconds < TimeSpan.MaxValue.TotalSeconds ? TimeSpan.FromSeconds(seconds) : null;
    }

    private static void AddPart(List<string> parts, int count, string unit)
    {
        if (count > 0)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"{count}{unit}"));
        }
    }

    [GeneratedRegex(@"\AP(?:([0-9]+)D)?(?:T(?:([0-9]+)H)?(?:([0-9]+)M)?(?:([0-9]+)S)?)?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Iso();

    [GeneratedRegex(@"\A(?:[0-9]+[dhms])+\z", RegexOptions.CultureInvariant)]
    private static partial Regex ShortWhole();

    [GeneratedRegex("([0-9]+)([dhms])", RegexOptions.CultureInvariant)]
    private static partial Regex ShortPair();
}
