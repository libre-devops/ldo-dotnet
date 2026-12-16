using System.Text;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Devices;

/// <summary>How a device's state reads: green for reporting, amber for a sensor in trouble, grey for gone quiet, red for not found.</summary>
public enum DeviceTone
{
    /// <summary>Reporting.</summary>
    Good,

    /// <summary>A sensor in trouble.</summary>
    Warning,

    /// <summary>Gone quiet, or not known.</summary>
    Quiet,

    /// <summary>Not in Defender.</summary>
    Problem,
}

/// <summary>Defender's words for a device made into a person's.</summary>
internal static class DeviceWords
{
    // Names already written as their makers write them.
    private static readonly HashSet<string> Whole = new(StringComparer.Ordinal) { "macOS", "iOS", "iPadOS", "Android" };

    /// <summary>A health status's name: NoSensorData to No sensor data.</summary>
    public static string Health(string health) => health switch
    {
        "Active" => AppTexts.DevicesHealthActive.Format(),
        "Inactive" => AppTexts.DevicesHealthInactive.Format(),
        _ => IncidentWords.Words(health),
    };

    /// <summary>How a health status is coloured.</summary>
    public static DeviceTone Tone(string health) => health switch
    {
        "Active" => DeviceTone.Good,
        "Inactive" or "Unknown" or "" => DeviceTone.Quiet,
        _ => DeviceTone.Warning,
    };

    /// <summary>An operating system and its version: Windows11 and 24H2 to Windows 11 24H2.</summary>
    public static string Os(string platform, string version)
    {
        string name = Whole.Contains(platform) ? platform : Spaced(platform);
        return version.Length > 0 ? $"{name} {version}" : name;
    }

    // WindowsServer2022 to Windows Server 2022: a space before a capital or the first digit.
    private static string Spaced(string value)
    {
        StringBuilder words = new(value.Length + 4);
        for (int index = 0; index < value.Length; index++)
        {
            if (index > 0 && StartsWord(value[index - 1], value[index]))
            {
                words.Append(' ');
            }

            words.Append(value[index]);
        }

        return words.ToString();
    }

    // A capital after a small letter, or the first of a run of digits, starts a word.
    private static bool StartsWord(char before, char letter)
    {
        if (char.IsWhiteSpace(before))
        {
            return false;
        }

        bool capital = char.IsUpper(letter) && !char.IsUpper(before);
        bool digits = char.IsDigit(letter) && !char.IsDigit(before);
        return capital || digits;
    }
}
