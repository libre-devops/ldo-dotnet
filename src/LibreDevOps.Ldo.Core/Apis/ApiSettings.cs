using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>
/// The APIs an HTTP request step can read: the settings file's <c>apis</c> table, each API by its
/// id, with a <c>name</c>, a <c>base_url</c> and how it is signed in to (<c>auth</c>: none, basic
/// with a <c>user</c>, or bearer). Its password or token is never in the file.
/// </summary>
public static partial class ApiSettings
{
    /// <summary>The settings file's table that holds them.</summary>
    public const string Section = "apis";

    /// <summary>The longest name an API may have.</summary>
    public const int LongestName = 64;

    private static readonly string[] Keys = ["name", "base_url", "auth", "user"];

    /// <summary>How an API may be signed in to, as the settings file names it.</summary>
    public static IReadOnlyList<string> AuthNames { get; } = ["none", "basic", "bearer"];

    /// <summary>Reads the APIs from the settings file's top level.</summary>
    /// <param name="file">The settings file's top level.</param>
    /// <returns>The APIs, in the file's order; none when it has no <c>apis</c> table.</returns>
    /// <exception cref="ConfigException">What the table says can't be used.</exception>
    public static IReadOnlyList<HttpApi> From(SettingsTable file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return file.Table(Section) is { } section ? [.. section.Tables().Select(Api)] : [];
    }

    /// <summary>Whether text can be an API's id: its key in the apis table, such as cmdb.</summary>
    /// <param name="id">The text.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsId(string id) => id is not null && IdShape().IsMatch(id);

    /// <summary>
    /// An API's base URL from what a person wrote: an absolute https address with a host, and no
    /// user or password, query, fragment, backslash or '.' or '..' segment. It is given ending in a
    /// slash, as every path goes under it.
    /// </summary>
    /// <param name="written">What was written.</param>
    /// <returns>The address, or null when it is not one.</returns>
    public static Uri? BaseUrlOf(string written)
    {
        ArgumentNullException.ThrowIfNull(written);
        string text = written.Trim();
        if (text.Any(char.IsControl) || text.Contains('\\', StringComparison.Ordinal) || text.Contains('?', StringComparison.Ordinal) || text.Contains('#', StringComparison.Ordinal)
            || !Uri.TryCreate(text, UriKind.Absolute, out Uri? address)
            || address.Scheme != Uri.UriSchemeHttps
            || address.Host.Length == 0
            || address.UserInfo.Length > 0
            || text.Contains('@', StringComparison.Ordinal))
        {
            return null;
        }

        // A '.' or '..' in the address as written would be read away before anything is sent, so the
        // address the person reads in the file would not be the one used.
        string path = text[(text.IndexOf("://", StringComparison.Ordinal) + 3)..];
        int slash = path.IndexOf('/', StringComparison.Ordinal);
        string[] segments = slash < 0 ? [] : path[(slash + 1)..].Split('/');
        if (segments.Any(segment => Uri.UnescapeDataString(segment) is "." or ".."))
        {
            return null;
        }

        return new Uri(address.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/");
    }

    private static HttpApi Api(SettingsTable item)
    {
        if (!IdShape().IsMatch(item.Key))
        {
            throw new ConfigException(CoreTexts.ApisBadId.With(new TextValue("id", item.Key)), CoreTexts.ApisBadIdHint.With());
        }

        item.AllowOnly(Keys);
        string name = item.Text("name")?.Trim() ?? item.Key;
        if (name.Length is 0 or > LongestName || name.Any(char.IsControl))
        {
            throw item.Wrong("name", $"the API's name as you read it, such as CMDB, of up to {LongestName} characters");
        }

        Uri baseUrl = BaseUrlOf(item.Required("base_url"))
            ?? throw item.Wrong("base_url", "an https address with a host and no user, password, query or fragment, such as https://cmdb.contoso.example/api/");
        ApiAuth auth = item.Required("auth") switch
        {
            "none" => ApiAuth.None,
            "basic" => ApiAuth.Basic,
            "bearer" => ApiAuth.Bearer,
            _ => throw item.Wrong("auth", "none, basic or bearer"),
        };
        string? user = item.Text("user")?.Trim();
        if (auth == ApiAuth.Basic && (user is not { Length: > 0 } || user.Length > LongestName || user.Contains(':', StringComparison.Ordinal) || user.Any(char.IsControl)))
        {
            throw item.Wrong("user", "the user the password is sent with, with no colon");
        }

        if (auth != ApiAuth.Basic && user is not null)
        {
            throw item.Wrong("user", "left out: a user goes only with auth basic");
        }

        return new HttpApi(item.Key, name, baseUrl, auth, user);
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]{0,63}\\z")]
    private static partial Regex IdShape();
}
