using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Diagnostics;

/// <summary>
/// Keeps a report of each failure nothing else caught, a text file in the app's local folder, the
/// newest <see cref="Keep" /> of them, so a crash leaves something to send with a report. A report
/// holds the error as .NET gives it, with anything shaped like a token or a password taken out
/// first: the app never puts one in an error, and this makes sure of it. A failure on the window's
/// thread lets the app carry on, unless more than <see cref="Storm" /> come within
/// <see cref="StormWindow" />, which means it is failing over and over and is better closed.
/// </summary>
/// <param name="folder">Where reports go, or null to write none.</param>
/// <param name="clock">Tells the time, for a report's name and for a storm.</param>
/// <param name="build">Which build this is, as the status bar says it.</param>
public sealed partial class CrashReports(string? folder, TimeProvider clock, string build)
{
    /// <summary>How many reports are kept.</summary>
    public const int Keep = 20;

    /// <summary>How many failures inside <see cref="StormWindow" /> the app carries on after.</summary>
    public const int Storm = 3;

    /// <summary>How close together failures must be to count as a storm.</summary>
    public static readonly TimeSpan StormWindow = TimeSpan.FromSeconds(10);

    private readonly Queue<DateTimeOffset> recent = new();
    private readonly Lock gate = new();
    private Exception? last;

    /// <summary>Writes a report of a failure and says whether the app may carry on.</summary>
    /// <param name="error">The failure.</param>
    /// <param name="place">Where it came from.</param>
    /// <returns>The report written, whether to carry on, and what to tell the person.</returns>
    public CrashRecord Record(Exception error, CrashPlace place)
    {
        ArgumentNullException.ThrowIfNull(error);
        DateTimeOffset now = clock.GetUtcNow();
        bool carryOn;
        bool again;
        lock (gate)
        {
            // A failure the window gave up on reaches the process's handler as well: one report.
            again = ReferenceEquals(error, last);
            last = error;
            recent.Enqueue(now);
            while (recent.Peek() <= now - StormWindow)
            {
                _ = recent.Dequeue();
            }

            carryOn = place != CrashPlace.Process && recent.Count <= Storm;
        }

        string? file = again ? null : Write(Describe(error, place, now, build), now);
        string note = file is null
            ? AppTexts.CrashNoteUnwritten.Format(new TextValue("error", Clean(error.Message)))
            : AppTexts.CrashNote.Format(new TextValue("file", file));
        return new CrashRecord(file, carryOn, note);
    }

    /// <summary>Gives the report of a failure: when, where, which build on what, and the error with tokens and passwords taken out.</summary>
    /// <param name="error">The failure.</param>
    /// <param name="place">Where it came from.</param>
    /// <param name="when">When it came.</param>
    /// <param name="build">Which build this is.</param>
    /// <returns>The report.</returns>
    public static string Describe(Exception error, CrashPlace place, DateTimeOffset when, string build)
    {
        ArgumentNullException.ThrowIfNull(error);
        string where = place switch
        {
            CrashPlace.Window => AppTexts.CrashWhereWindow.Format(),
            CrashPlace.Task => AppTexts.CrashWhereTask.Format(),
            CrashPlace.Process => AppTexts.CrashWhereProcess.Format(),
            _ => place.ToString(),
        };
        StringBuilder report = new();
        _ = report.AppendLine(AppTexts.CrashTitle.Format())
            .AppendLine(CultureInfo.InvariantCulture, $"{AppTexts.CrashWhen.Format()}: {when.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss.fff'Z'}")
            .AppendLine(CultureInfo.InvariantCulture, $"{AppTexts.CrashWhere.Format()}: {where}")
            .AppendLine(CultureInfo.InvariantCulture, $"{AppTexts.CrashBuild.Format()}: {build}")
            .AppendLine(CultureInfo.InvariantCulture, $"{AppTexts.CrashOn.Format()}: {RuntimeInformation.FrameworkDescription}, {RuntimeInformation.OSDescription}")
            .AppendLine()
            .AppendLine(Clean(error.ToString()));
        return report.ToString();
    }

    /// <summary>Gives text with anything shaped like a token, a password or a secret taken out.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text, safe to keep.</returns>
    public static string Clean(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string clean = JsonWebToken().Replace(text, "[token removed]");
        clean = Scheme().Replace(clean, "$1 [removed]");
        return Named().Replace(clean, "$1$2[removed]");
    }

    private string? Write(string report, DateTimeOffset now)
    {
        if (folder is null)
        {
            return null;
        }

        try
        {
            _ = Directory.CreateDirectory(folder);
            string stem = string.Create(CultureInfo.InvariantCulture, $"crash-{now.UtcDateTime:yyyyMMdd-HHmmss-fff}");
            string path = Path.Join(folder, stem + ".txt");
            for (int other = 2; File.Exists(path); other++)
            {
                path = Path.Join(folder, string.Create(CultureInfo.InvariantCulture, $"{stem}-{other}.txt"));
            }

            File.WriteAllText(path, report);
            foreach (FileInfo old in new DirectoryInfo(folder).GetFiles("crash-*.txt").OrderByDescending(file => file.Name, StringComparer.Ordinal).Skip(Keep))
            {
                old.Delete();
            }

            return path;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // A JSON web token, as Entra gives: three parts in base64url, the first a JSON header.
    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]{4,}\.[A-Za-z0-9_-]{4,}\.[A-Za-z0-9_-]*", RegexOptions.CultureInvariant)]
    private static partial Regex JsonWebToken();

    // An Authorization value: Bearer or Basic and what follows.
    [GeneratedRegex(@"\b(Bearer|Basic)\s+[A-Za-z0-9._~+/=-]{7,}[A-Za-z0-9_~+/=-]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Scheme();

    // A form, query or JSON value by a name that holds a secret.
    [GeneratedRegex(@"\b(client_secret|password|access_token|refresh_token|id_token|code_verifier|api_token|token)(""?\s*[=:]\s*""?)[^&\s"",}]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Named();
}
