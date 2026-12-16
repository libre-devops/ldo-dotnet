using System.Globalization;
using System.Text;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Incidents;

/// <summary>Graph's words for an incident's severity, status and classification, as a person reads them.</summary>
internal static class IncidentWords
{
    /// <summary>A severity's name.</summary>
    public static string Severity(string severity) => severity.ToUpperInvariant() switch
    {
        "HIGH" => AppTexts.IncidentsSeverityHigh.Format(),
        "MEDIUM" => AppTexts.IncidentsSeverityMedium.Format(),
        "LOW" => AppTexts.IncidentsSeverityLow.Format(),
        "INFORMATIONAL" => AppTexts.IncidentsSeverityInformational.Format(),
        _ => Words(severity),
    };

    /// <summary>A status's name.</summary>
    public static string Status(string status) => status switch
    {
        "active" => AppTexts.IncidentsStatusActive.Format(),
        "inProgress" => AppTexts.IncidentsStatusInProgress.Format(),
        "awaitingAction" => AppTexts.IncidentsStatusAwaiting.Format(),
        "resolved" => AppTexts.IncidentsStatusResolved.Format(),
        "redirected" => AppTexts.IncidentsStatusRedirected.Format(),
        _ => Words(status),
    };

    /// <summary>A classification's or determination's name: Graph's camel case as words, or "Not set".</summary>
    public static string Verdict(string value) => value is "" or "unknown" or "unknownFutureValue" ? AppTexts.IncidentsNotSet.Format() : Words(value);

    // truePositive -> True positive.
    internal static string Words(string value)
    {
        if (value.Length == 0)
        {
            return "-";
        }

        StringBuilder words = new(value.Length + 4);
        foreach (char letter in value)
        {
            if (char.IsUpper(letter) && words.Length > 0)
            {
                words.Append(' ').Append(char.ToLower(letter, CultureInfo.InvariantCulture));
            }
            else
            {
                words.Append(words.Length == 0 ? char.ToUpper(letter, CultureInfo.InvariantCulture) : letter);
            }
        }

        return words.ToString();
    }
}
