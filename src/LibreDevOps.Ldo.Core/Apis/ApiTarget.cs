using System.Buffers;
using System.Text;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>
/// The rules for what an HTTP request step sends, as a runbook writes it with placeholders for the
/// run's values (<see cref="RunText" />): a path under its API's base URL, and a query. A path never
/// leaves the base URL: no segment is '.' or '..', however it is written, none is empty, and none
/// holds a backslash, '?', '#' or a control character; it never starts with a scheme. Each segment
/// is escaped on its own, so a value never adds a segment or takes one away. A query parameter's
/// name is a plain token, and never the name a secret goes by; its value is escaped when it is sent.
/// </summary>
public static partial class ApiTarget
{
    /// <summary>The longest path a step may write.</summary>
    public const int LongestPath = 1000;

    /// <summary>The longest query value a step may write.</summary>
    public const int LongestValue = 1000;

    /// <summary>The most query parameters a step may have.</summary>
    public const int MostParameters = 20;

    // The longest value an error repeats.
    private const int LongestShown = 100;

    // What a segment never holds once its escapes are read: a separator, an escape of its own (an
    // escape written twice, which a server could read twice), or the start of a query or fragment.
    private static readonly SearchValues<char> NeverInSegment = SearchValues.Create("/\\%?#");

    // The names a secret goes by in a query. An API that takes one there is signed in to another
    // way, or not at all: a secret written in a runbook would be in its file, on its page and in its
    // trace.
    private static readonly HashSet<string> SecretNames = new(
        ["access_token", "api_key", "api-key", "api_token", "apikey", "apitoken", "auth", "authorization", "client_secret", "passwd", "password", "pwd", "secret", "sig", "signature", "subscription-key", "token", "x-api-key"],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether a path, as a runbook writes it, can go under an API's base URL. Its placeholders stand for values checked as it runs.</summary>
    /// <param name="path">The path as written, such as v1/changes or /v1/sites/{site}/.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.Length <= LongestPath && Segments(Placeholder().Replace(path, "x")) is not null;
    }

    /// <summary>Whether a query parameter's name can be sent: letters, digits, '_', '.', '-', '[' and ']', perhaps after a '$', and not the name a secret goes by.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsQueryName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return QueryName().IsMatch(name) && !SecretNames.Contains(name);
    }

    /// <summary>Whether a query parameter's name is one a secret goes by, such as api_key or token.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsSecretName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return SecretNames.Contains(name);
    }

    /// <summary>Whether a query value, as a runbook writes it, can be sent: one line of up to <see cref="LongestValue" /> characters.</summary>
    /// <param name="value">The value as written.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsQueryValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Length <= LongestValue && !value.Any(char.IsControl);
    }

    /// <summary>
    /// The path to send after the API's base URL: the path as written, its placeholders filled and
    /// each segment escaped on its own. A value never holds '/', a backslash, '%', '?', '#' or a
    /// control character, and never makes a segment '.' or '..' or empties it.
    /// </summary>
    /// <param name="api">The API's name, for an error.</param>
    /// <param name="path">The path as written.</param>
    /// <param name="values">What fills each placeholder, by name; a placeholder with none stays as written.</param>
    /// <returns>The path, escaped, with no slash before it, and one after it when it was written with one.</returns>
    /// <exception cref="ConfigException">The path as written can't go under a base URL.</exception>
    /// <exception cref="InputException">A value can't go in the path, or one it needs is empty.</exception>
    public static string Path(string api, string path, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(values);
        if (!IsPath(path))
        {
            throw new ConfigException(CoreTexts.ApisPathBad.With(new TextValue("api", api), new TextValue("path", Shown(path))), CoreTexts.ApisPathBadHint.With());
        }

        string inner = path.StartsWith('/') ? path[1..] : path;
        bool trailing = inner.EndsWith('/');
        inner = trailing ? inner[..^1] : inner;
        return string.Join('/', inner.Split('/').Select(written => Uri.EscapeDataString(Filled(written, values)))) + (trailing ? "/" : string.Empty);
    }

    /// <summary>
    /// The query to send: each parameter's value with its placeholders filled, not yet escaped. A
    /// parameter whose value is only placeholders, each left empty at Run, is left out, as an
    /// optional input is meant to be.
    /// </summary>
    /// <param name="api">The API's name, for an error.</param>
    /// <param name="query">The parameters as written, in order.</param>
    /// <param name="values">What fills each placeholder, by name; a placeholder with none stays as written.</param>
    /// <returns>The parameters to send, in order.</returns>
    /// <exception cref="ConfigException">A parameter as written can't be sent.</exception>
    /// <exception cref="InputException">A value given at Run can't go in the query.</exception>
    public static IReadOnlyList<KeyValuePair<string, string>> Query(string api, IReadOnlyList<KeyValuePair<string, string>> query, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(values);
        List<KeyValuePair<string, string>> sent = [];
        foreach ((string name, string written) in query)
        {
            if (!IsQueryName(name) || !IsQueryValue(written))
            {
                throw new ConfigException(CoreTexts.ApisQueryName.With(new TextValue("api", api), new TextValue("name", Shown(name))), CoreTexts.ApisQueryNameHint.With());
            }

            foreach (string used in RunText.Names(written))
            {
                if (values.TryGetValue(used, out string? value) && value.Any(char.IsControl))
                {
                    throw new InputException(CoreTexts.ApisQueryValue.With(new TextValue("name", used)), CoreTexts.ApisQueryValueHint.With());
                }
            }

            string filled = RunText.Fill(written, values);
            if (filled.Length > 0 || written.Length == 0)
            {
                sent.Add(new KeyValuePair<string, string>(name, filled));
            }
        }

        return sent;
    }

    /// <summary>The request line a person reads: GET and the address, as sent.</summary>
    /// <param name="address">The address.</param>
    /// <returns>The line.</returns>
    public static string RequestLine(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return "GET " + address.AbsoluteUri;
    }

    /// <summary>
    /// Whether the address a request goes to is the one its path makes under the API's base URL:
    /// the same scheme, host and port, no user, and the base URL's path then the step's, as written.
    /// Anything that read the path again, as a '..' would be, makes it another address.
    /// </summary>
    /// <param name="address">The address the request goes to.</param>
    /// <param name="baseUrl">The API's base URL.</param>
    /// <param name="path">The path sent (<see cref="Path" />).</param>
    /// <returns>Whether it is.</returns>
    internal static bool IsUnder(Uri address, Uri baseUrl, string path) =>
        Origin.IsSame(address, baseUrl)
        && address.UserInfo.Length == 0
        && string.Equals(address.AbsolutePath, baseUrl.AbsolutePath.TrimEnd('/') + "/" + path, StringComparison.Ordinal);

    // The segments of a path as written, each with its escapes read once; null when it can't go
    // under a base URL. One slash may start it and one may end it: any other empty segment is refused.
    private static List<string>? Segments(string path)
    {
        if (path.Length == 0 || path.Any(char.IsControl) || Scheme().IsMatch(path))
        {
            return null;
        }

        string inner = path.StartsWith('/') ? path[1..] : path;
        inner = inner.EndsWith('/') ? inner[..^1] : inner;
        if (inner.Length == 0)
        {
            return null;
        }

        List<string> segments = [];
        foreach (string written in inner.Split('/'))
        {
            if (Decoded(written) is not { } segment || !IsSegment(segment))
            {
                return null;
            }

            segments.Add(segment);
        }

        return segments;
    }

    // A segment with each escape read once; null when an escape is broken: a % not before two hex digits.
    private static string? Decoded(string written)
    {
        for (int at = written.IndexOf('%', StringComparison.Ordinal); at >= 0; at = written.IndexOf('%', at + 1))
        {
            if (at + 2 >= written.Length || !char.IsAsciiHexDigit(written[at + 1]) || !char.IsAsciiHexDigit(written[at + 2]))
            {
                return null;
            }
        }

        return Uri.UnescapeDataString(written);
    }

    private static bool IsSegment(string segment) =>
        segment.Length > 0 && segment is not "." and not ".." && !segment.AsSpan().ContainsAny(NeverInSegment) && !segment.Any(char.IsControl);

    // One segment as written: its own text with its escapes read, and each placeholder its value,
    // checked. The path as written was checked whole before.
    private static string Filled(string written, IReadOnlyDictionary<string, string> values)
    {
        StringBuilder segment = new(written.Length);
        List<string> named = [];
        int at = 0;
        foreach (Match match in Placeholder().Matches(written))
        {
            segment.Append(Uri.UnescapeDataString(written[at..match.Index]));
            string name = match.Groups["name"].Value;
            if (values.TryGetValue(name, out string? value))
            {
                if (value.AsSpan().ContainsAny(NeverInSegment) || value.Any(char.IsControl) || value is "." or "..")
                {
                    throw BadValue(name, value);
                }

                segment.Append(value);
                named.Add(name);
            }
            else
            {
                segment.Append(match.Value);
            }

            at = match.Index + match.Length;
        }

        segment.Append(Uri.UnescapeDataString(written[at..]));
        string whole = segment.ToString();
        if (whole.Length == 0)
        {
            throw new InputException(CoreTexts.ApisPathValueEmpty.With(new TextValue("name", named[0])), CoreTexts.ApisPathValueEmptyHint.With());
        }

        return whole is "." or ".." ? throw BadValue(named[0], values[named[0]]) : whole;
    }

    private static InputException BadValue(string name, string value) =>
        new(CoreTexts.ApisPathValue.With(new TextValue("name", name), new TextValue("value", Shown(value))), CoreTexts.ApisPathValueHint.With());

    // A value as an error repeats it: on one line, and cut when long.
    private static string Shown(string value)
    {
        string line = new([.. value.Select(letter => char.IsControl(letter) ? ' ' : letter)]);
        return line.Length > LongestShown ? line[..(LongestShown - 3)] + "..." : line;
    }

    // A placeholder as RunText reads one: a brace, a name, a brace.
    [GeneratedRegex("\\{(?<name>[A-Za-z_][A-Za-z0-9_]{0,62})\\}", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();

    // A scheme at the start, as in https: or javascript:.
    [GeneratedRegex("^[A-Za-z][A-Za-z0-9+.-]*:", RegexOptions.CultureInvariant)]
    private static partial Regex Scheme();

    [GeneratedRegex("^\\$?[A-Za-z0-9_][A-Za-z0-9_.\\-\\[\\]]{0,63}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex QueryName();
}
