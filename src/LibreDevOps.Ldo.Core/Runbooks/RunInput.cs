using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// Something a runbook asks for when it is run, such as the device to look at: checked as its kind
/// says before the run starts, and given to the runbook's hunts by name. A note is the exception:
/// it goes only into the Jira steps' own text and the run report.
/// </summary>
/// <param name="Name">What the hunts call it: letters, digits and underscores.</param>
/// <param name="Kind">What kind of thing it is.</param>
/// <param name="Optional">Whether a run may start without it, when it is given as empty text.</param>
public sealed partial record RunInput(string Name, RunInputKind Kind, bool Optional = false)
{
    /// <summary>The most characters a note holds, its line breaks counted as one each.</summary>
    public const int LongestNote = 4_000;

    /// <summary>The value as typed, made plain (trimmed; a hash in lower case; an address as .NET writes it; a note's line breaks \n), or null when it is not one of its kind. Empty text is null too.</summary>
    /// <param name="typed">What was typed.</param>
    /// <returns>The value, or null.</returns>
    public string? Check(string? typed)
    {
        string text = (typed ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return null;
        }

        return Kind switch
        {
            RunInputKind.Device => text.Length <= 253 && DeviceShape().IsMatch(text) ? text : null,
            RunInputKind.User => UserShape().IsMatch(text) ? text : null,
            RunInputKind.Ip => (FourParts().IsMatch(text) || text.Contains(':', StringComparison.Ordinal))
                && IPAddress.TryParse(text, out IPAddress? address) && address.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6
                ? address.ToString()
                : null,
            RunInputKind.Incident => IncidentShape().IsMatch(text) ? long.Parse(text, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) : null,
            RunInputKind.Hash => HashShape().IsMatch(text) ? Lower(text) : null,
            RunInputKind.Note => Note(text),
            RunInputKind.Text or _ => text.Length <= 256 && !text.Any(char.IsControl) ? text : null,
        };
    }

    // A line break typed on Windows is two characters: counted as one, as it is kept.
    private static string? Note(string text)
    {
        string note = text.ReplaceLineEndings("\n");
        return note.Length <= LongestNote && !note.Any(letter => char.IsControl(letter) && letter is not ('\t' or '\n')) ? note : null;
    }

    // Defender's tables hold hashes in lower case, and KQL's == tells cases apart, so a hash pasted
    // in capitals is put as they hold it. It is hex, so no culture's rules come into it.
#pragma warning disable CA1308 // Lower case is what Defender's tables hold, not a choice of ours.
    private static string Lower(string hex) => hex.ToLowerInvariant();
#pragma warning restore CA1308

    // A host name, or a name of labels with dots between, as DNS has them.
    [GeneratedRegex("^[A-Za-z0-9](?:[A-Za-z0-9-]{0,62})(?:\\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,62}))*\\z")]
    private static partial Regex DeviceShape();

    // A sign-in name with a domain, or an account name alone.
    [GeneratedRegex("^[A-Za-z0-9._%+'-]{1,64}(?:@[A-Za-z0-9](?:[A-Za-z0-9.-]{0,252}))?\\z")]
    private static partial Regex UserShape();

    // .NET reads 203.0.113 and 42 as addresses too, as old programs did: an IPv4 address here has four parts.
    [GeneratedRegex("^[0-9]{1,3}(?:\\.[0-9]{1,3}){3}\\z")]
    private static partial Regex FourParts();

    [GeneratedRegex("^[0-9]{1,12}\\z")]
    private static partial Regex IncidentShape();

    // MD5, SHA-1 or SHA-256.
    [GeneratedRegex("^(?:[0-9A-Fa-f]{32}|[0-9A-Fa-f]{40}|[0-9A-Fa-f]{64})\\z")]
    private static partial Regex HashShape();
}
