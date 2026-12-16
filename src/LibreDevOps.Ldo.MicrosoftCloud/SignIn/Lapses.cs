using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>Reads why a sign-in lapsed from Entra ID's codes, as the other ldo tools do.</summary>
internal static partial class Lapses
{
    private static readonly Dictionary<string, TextEntry> Reasons = new(StringComparer.Ordinal)
    {
        ["AADSTS700082"] = CloudTexts.LapseUnused,
        ["AADSTS70043"] = CloudTexts.LapseFrequency,
        ["AADSTS70044"] = CloudTexts.LapseFrequency,
        ["AADSTS50173"] = CloudTexts.LapseRevoked,
        ["AADSTS50132"] = CloudTexts.LapsePasswordChanged,
        ["AADSTS50133"] = CloudTexts.LapsePasswordChanged,
        ["AADSTS50055"] = CloudTexts.LapsePasswordExpired,
        ["AADSTS50076"] = CloudTexts.LapseMfaRequired,
        ["AADSTS50078"] = CloudTexts.LapseMfaExpired,
        ["AADSTS50079"] = CloudTexts.LapseMfaSetup,
        ["AADSTS50158"] = CloudTexts.LapseExternal,
    };

    /// <summary>Gives every Entra ID code in a message, in order.</summary>
    public static IEnumerable<string> Codes(string message) => Code().Matches(message).Select(match => match.Value);

    /// <summary>Gives why a sign-in lapsed: the first code in the table, else no Azure CLI sign-in when the message says to run az login, else null.</summary>
    public static Phrase? Reason(string message)
    {
        foreach (string code in Codes(message))
        {
            if (Reasons.TryGetValue(code, out TextEntry? reason))
            {
                return reason.With();
            }
        }

        return message.Contains("az login", StringComparison.Ordinal) ? CloudTexts.LapseNoSignIn.With() : null;
    }

    [GeneratedRegex(@"AADSTS\d+")]
    private static partial Regex Code();
}
