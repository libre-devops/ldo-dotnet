using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>Device names as a person types them: checked before they go into a query, and the names to try for each.</summary>
public static partial class MachineNames
{
    /// <summary>The most names looked up in one go.</summary>
    public const int Most = 200;

    /// <summary>A name as a device name that can go into a query: only what a host name holds, so no quote, space or operator gets in.</summary>
    /// <param name="name">The name as typed.</param>
    /// <returns>The name, trimmed, without a trailing dot.</returns>
    /// <exception cref="InputException">It is not a device name.</exception>
    public static string Host(string name)
    {
        string trimmed = (name ?? string.Empty).Trim().TrimEnd('.');
        return HostPattern().IsMatch(trimmed)
            ? trimmed
            : throw new InputException(CloudTexts.MachineNameBad.With(new TextValue("name", name ?? string.Empty)), CloudTexts.MachineNameBadHint.With());
    }

    /// <summary>The host part of a name: web01.corp.example to web01.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Its first label.</returns>
    public static string FirstLabel(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string trimmed = name.Trim().TrimEnd('.');
        int dot = trimmed.IndexOf('.', StringComparison.Ordinal);
        return dot < 0 ? trimmed : trimmed[..dot];
    }

    /// <summary>The names to try for a device, most specific first: the FQDN, then the short name.</summary>
    /// <param name="name">The name, checked.</param>
    /// <returns>One name, or two.</returns>
    public static IReadOnlyList<string> Candidates(string name)
    {
        string full = Host(name);
        string first = FirstLabel(full);
        return string.Equals(first, full, StringComparison.OrdinalIgnoreCase) ? [full] : [full, first];
    }

    /// <summary>The names in what was typed or pasted: split on commas, spaces and lines, blanks and repeats (any case) dropped, the first spelling kept.</summary>
    /// <param name="typed">The text.</param>
    /// <returns>The names, in order.</returns>
    public static IReadOnlyList<string> Split(string typed)
    {
        List<string> names = [];
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        foreach (string name in (typed ?? string.Empty).Split([',', ' ', '\t', '\r', '\n', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (seen.Add(name.TrimEnd('.')))
            {
                names.Add(name);
            }
        }

        return names;
    }

    /// <summary>An OData string literal: the value in single quotes, any inside doubled.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The literal.</returns>
    internal static string Quoted(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,252}\z", RegexOptions.CultureInvariant)]
    private static partial Regex HostPattern();
}
