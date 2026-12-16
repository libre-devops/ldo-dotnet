using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Profiles;

/// <summary>
/// The Atlassian sites the app can open: the settings file's <c>atlassian</c> table, laid out as
/// the CLI's (<c>default_profile</c>, and <c>profiles</c> with a <c>site</c> and an <c>email</c>).
/// The API token is never in the file.
/// </summary>
/// <param name="Profiles">The profiles, in the file's order.</param>
/// <param name="DefaultProfile">The name of the profile to open, or null for the first.</param>
public sealed partial record AtlassianSettings(IReadOnlyList<AtlassianProfile> Profiles, string? DefaultProfile)
{
    /// <summary>The settings file's table that holds them.</summary>
    public const string Section = "atlassian";

    private static readonly string[] SectionKeys = ["default_profile", "profiles"];
    private static readonly string[] ProfileKeys = ["site", "email", "description"];

    // The CLI reads its token from an environment variable this names; the app keeps it in the
    // person's secret store, so the key does no harm and is let be.
    private static readonly string[] CliOnlyKeys = ["token_env"];

    /// <summary>Settings with no profile in them.</summary>
    public static AtlassianSettings Empty { get; } = new([], null);

    /// <summary>The profile to open: the one named as the default, else the first, else none.</summary>
    public AtlassianProfile? Default => Profiles.FirstOrDefault(profile => profile.Name == DefaultProfile) ?? (Profiles.Count > 0 ? Profiles[0] : null);

    /// <summary>Reads the profiles from the settings file's top level.</summary>
    /// <param name="file">The settings file's top level.</param>
    /// <returns>The profiles; none when the file has no <c>atlassian</c> table.</returns>
    /// <exception cref="ConfigException">What the table says cannot be used.</exception>
    public static AtlassianSettings From(SettingsTable file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Table(Section) is not { } section)
        {
            return Empty;
        }

        section.AllowOnly(SectionKeys);
        List<AtlassianProfile> profiles = [.. (section.Table("profiles")?.Tables() ?? []).Select(Profile)];
        string? named = section.Text("default_profile");
        if (named is not null && profiles.All(profile => profile.Name != named))
        {
            throw new ConfigException(AtlassianTexts.SettingsNoDefault.With(new TextValue("name", named)), CoreTexts.SettingsFixHint.With());
        }

        return new AtlassianSettings(profiles, named);
    }

    /// <summary>
    /// A site's address from what a person wrote: a bare name (contoso) is
    /// https://contoso.atlassian.net, as in the CLI; anything else must be an https address with
    /// no path.
    /// </summary>
    /// <param name="written">What was written.</param>
    /// <returns>The address, or null when it is neither.</returns>
    public static Uri? SiteOf(string written)
    {
        ArgumentNullException.ThrowIfNull(written);
        string text = written.Trim();
        if (SiteName().IsMatch(text))
        {
            return new Uri($"https://{text}.atlassian.net");
        }

        return Uri.TryCreate(text, UriKind.Absolute, out Uri? address)
            && address.Scheme == Uri.UriSchemeHttps
            && address.AbsolutePath == "/"
            && address.Query.Length == 0
            && address.UserInfo.Length == 0
            ? new Uri(address.GetLeftPart(UriPartial.Authority))
            : null;
    }

    private static AtlassianProfile Profile(SettingsTable item)
    {
        if (!ProfileName().IsMatch(item.Key))
        {
            throw new ConfigException(AtlassianTexts.SettingsBadName.With(new TextValue("name", item.Key)), AtlassianTexts.SettingsBadNameHint.With());
        }

        item.AllowOnly(ProfileKeys, CliOnlyKeys);
        Uri site = SiteOf(item.Required("site")) ?? throw item.Wrong("site", "a site name such as contoso, or its https address with no path");
        string email = item.Required("email").Trim();
        if (!Email().IsMatch(email))
        {
            throw item.Wrong("email", "an email address");
        }

        return new AtlassianProfile(item.Key, site, email) { Description = item.Text("description") };
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]*\\z")]
    private static partial Regex SiteName();

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]{0,63}\\z")]
    private static partial Regex ProfileName();

    // As the CLI checks it: something, an at sign, something with a dot in it, and no spaces or colons
    // (a colon would end the account in HTTP Basic).
    [GeneratedRegex(@"^[^@\s:]+@[^@\s:]+\.[^@\s:]+\z")]
    private static partial Regex Email();
}
