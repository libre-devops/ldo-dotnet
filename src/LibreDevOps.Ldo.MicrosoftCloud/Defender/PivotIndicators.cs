using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>What a pivot looks for.</summary>
public enum PivotKind
{
    /// <summary>IP addresses.</summary>
    Ip,

    /// <summary>Files' hashes: MD5, SHA-1 or SHA-256, told apart by length.</summary>
    Hash,

    /// <summary>Users, by user principal name.</summary>
    User,
}

/// <summary>
/// One value a pivot looks for: as it was given, the family of column that holds it (ip, sha256,
/// sha1, md5 or user), and the spellings searched, in lower case (an IPv4 address also as IPv6
/// writes it).
/// </summary>
/// <param name="Given">As it was given.</param>
/// <param name="Family">The family of column that holds it.</param>
/// <param name="Searched">The spellings searched.</param>
public sealed record PivotIndicator(string Given, string Family, IReadOnlyList<string> Searched);

/// <summary>
/// The indicators a pivot is given, each checked as its kind before it goes near a query, as
/// <c>ldo xdr pivot</c> checks them: an address as an address, a hash by its length and digits, a
/// user principal name by a pattern.
/// </summary>
public static partial class PivotIndicators
{
    /// <summary>The most indicators one query looks for.</summary>
    public const int Most = 1000;

    /// <summary>The indicators in some values, each checked as the kind, without repeats.</summary>
    /// <param name="kind">What they are.</param>
    /// <param name="values">The values as given.</param>
    /// <returns>The indicators, in order.</returns>
    /// <exception cref="InputException">One is not of the kind, there are none, or there are more than one query takes.</exception>
    public static IReadOnlyList<PivotIndicator> Read(PivotKind kind, IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        Dictionary<string, PivotIndicator> found = new(StringComparer.Ordinal);
        IEnumerable<PivotIndicator> given = values
            .Select(value => (value ?? string.Empty).Trim())
            .Where(text => text.Length > 0)
            .Select(text => Checked(kind, text));
        foreach (PivotIndicator indicator in given)
        {
            found.TryAdd(indicator.Searched[0], indicator);
        }

        if (found.Count == 0)
        {
            throw new InputException(CloudTexts.PivotNone.With(), CloudTexts.PivotNoneHint.With());
        }

        return found.Count > Most
            ? throw new InputException(
                CloudTexts.PivotTooMany.With(new TextValue("count", found.Count.ToString("N0", CultureInfo.InvariantCulture)), new TextValue("most", Most.ToString("N0", CultureInfo.InvariantCulture))),
                CloudTexts.PivotTooManyHint.With())
            : [.. found.Values];
    }

    /// <summary>The families a kind's indicators can be: a hash is told apart by its length.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The families.</returns>
    public static IReadOnlyList<string> Families(PivotKind kind) => kind switch
    {
        PivotKind.Ip => ["ip"],
        PivotKind.Hash => ["sha256", "sha1", "md5"],
        PivotKind.User or _ => ["user"],
    };

    /// <summary>Text in lower case, A to Z only: every indicator is ASCII once checked, and Kusto's tolower and this agree on it.</summary>
    /// <param name="text">The text.</param>
    /// <returns>It in lower case.</returns>
    public static string AsciiLower(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder lower = new(text.Length);
        foreach (char letter in text)
        {
            lower.Append(letter is >= 'A' and <= 'Z' ? (char)(letter + ('a' - 'A')) : letter);
        }

        return lower.ToString();
    }

    // One value checked as the kind.
    private static PivotIndicator Checked(PivotKind kind, string text) => kind switch
    {
        PivotKind.Ip => Ip(text),
        PivotKind.Hash => Hash(text),
        PivotKind.User or _ => User(text),
    };

    // An address: IPv4 as itself and as IPv6 writes it (::ffff:203.0.113.7, which device events
    // hold), IPv6 in its short form.
    private static PivotIndicator Ip(string text)
    {
        if (!IpText().IsMatch(text) || !IPAddress.TryParse(text, out IPAddress? address) || !Strict(text, address))
        {
            throw new InputException(CloudTexts.PivotNotIp.With(new TextValue("value", text)), CloudTexts.PivotNotIpHint.With());
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6 && !address.IsIPv4MappedToIPv6)
        {
            return new PivotIndicator(text, "ip", [ShortIpv6(address)]);
        }

        string four = (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
        return new PivotIndicator(text, "ip", [four, "::ffff:" + four]);
    }

    // .NET reads 10.1 and 010.0.0.1 as addresses; Python's ipaddress, which the CLI uses, does
    // not, so an IPv4 address here is four numbers without leading zeros.
    private static bool Strict(string text, IPAddress address) =>
        address.AddressFamily == AddressFamily.InterNetworkV6 ? text.Contains(':', StringComparison.Ordinal) : DottedQuad().IsMatch(text);

    // An IPv6 address as RFC 5952 and Python's ipaddress write it: hextets in lower-case hex
    // without leading zeros, and the longest run of two or more zero hextets (the first, on a
    // tie) as ::.
    private static string ShortIpv6(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        string[] hextets = [.. Enumerable.Range(0, 8).Select(at => ((bytes[at * 2] << 8) | bytes[(at * 2) + 1]).ToString("x", CultureInfo.InvariantCulture))];
        (int start, int length) = (-1, 0);
        for (int at = 0; at < 8;)
        {
            int run = 0;
            while (at + run < 8 && hextets[at + run] == "0")
            {
                run++;
            }

            if (run > length)
            {
                (start, length) = (at, run);
            }

            at += Math.Max(run, 1);
        }

        if (length < 2)
        {
            return string.Join(':', hextets);
        }

        return string.Join(':', hextets[..start]) + "::" + string.Join(':', hextets[(start + length)..]);
    }

    private static PivotIndicator Hash(string text)
    {
        string? family = HexText().IsMatch(text)
            ? text.Length switch
            {
                32 => "md5",
                40 => "sha1",
                64 => "sha256",
                _ => null,
            }
            : null;
        return family is null
            ? throw new InputException(CloudTexts.PivotNotHash.With(new TextValue("value", text)), CloudTexts.PivotNotHashHint.With())
            : new PivotIndicator(text, family, [AsciiLower(text)]);
    }

    private static PivotIndicator User(string text) =>
        UpnText().IsMatch(text)
            ? new PivotIndicator(text, "user", [AsciiLower(text)])
            : throw new InputException(CloudTexts.PivotNotUser.With(new TextValue("value", text)), CloudTexts.PivotNotUserHint.With());

    [GeneratedRegex(@"\A[0-9A-Fa-f:.]{2,45}\z")]
    private static partial Regex IpText();

    [GeneratedRegex(@"\A(?:(?:25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])\.){3}(?:25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])\z")]
    private static partial Regex DottedQuad();

    [GeneratedRegex(@"\A[0-9A-Fa-f]+\z")]
    private static partial Regex HexText();

    // A user principal name, in the characters Entra ID allows before the @ (and + and #, which
    // guests' names have). Letters with accents are left out, as the query compares in lower case.
    [GeneratedRegex(@"\A[A-Za-z0-9'._!#^~+-]{1,64}@[A-Za-z0-9.-]{1,255}\z")]
    private static partial Regex UpnText();
}
