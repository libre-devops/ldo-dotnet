using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Profiles;

/// <summary>
/// The Microsoft profiles the app can open: the settings file's <c>microsoft</c> table, laid out
/// as the CLI's config lays it out (<c>default_profile</c>, and a table of <c>profiles</c> with
/// the CLI's keys), so a profile reads the same in both. The CLI's keys for what the app does not
/// do yet are let be; any other is refused, so a typo fails loudly.
/// </summary>
/// <param name="Profiles">The profiles, in the file's order.</param>
/// <param name="DefaultProfile">The name of the profile to open, or null for the first.</param>
public sealed partial record ProfileSettings(IReadOnlyList<TenantProfile> Profiles, string? DefaultProfile)
{
    /// <summary>The settings file's table that holds them.</summary>
    public const string Section = "microsoft";

    private static readonly string[] SectionKeys = ["default_profile", "profiles"];
    private static readonly string[] ProfileKeys = ["tenant_id", "auth", "cloud", "client_id", "subscription_id", "description", "keep_sign_in", "workspace", "workspace_id", "vaults"];

    // The CLI's own keys, for what the app does not do yet: copied across, they do no harm.
    private static readonly string[] CliOnlyKeys = ["mde_url", "token_cache"];
    private static readonly string[] Methods = ["azure-cli", "interactive"];
    private static readonly string[] CliOnlyMethods = ["device-code", "client-secret", "workload-identity", "managed-identity"];

    /// <summary>Settings with no profile in them.</summary>
    public static ProfileSettings Empty { get; } = new([], null);

    /// <summary>The profile to open: the one named as the default, else the first, else none.</summary>
    public TenantProfile? Default => Profiles.FirstOrDefault(profile => profile.Name == DefaultProfile) ?? (Profiles.Count > 0 ? Profiles[0] : null);

    /// <summary>
    /// Whether a text could be a profile's name: a letter or digit, then up to 63 letters, digits,
    /// dots, underscores or hyphens. It says nothing of whether the file has such a profile.
    /// </summary>
    /// <param name="name">The text.</param>
    /// <returns>Whether it could.</returns>
    public static bool IsName(string? name) => name is not null && NameShape().IsMatch(name);

    /// <summary>Reads the profiles from the settings file's top level.</summary>
    /// <param name="file">The settings file's top level.</param>
    /// <returns>The profiles; none when the file has no <c>microsoft</c> table.</returns>
    /// <exception cref="ConfigException">What the table says cannot be used.</exception>
    public static ProfileSettings From(SettingsTable file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Table(Section) is not { } section)
        {
            return Empty;
        }

        section.AllowOnly(SectionKeys);
        List<TenantProfile> profiles = [.. (section.Table("profiles")?.Tables() ?? []).Select(Profile)];
        string? named = section.Text("default_profile");
        if (named is not null && profiles.All(profile => profile.Name != named))
        {
            throw new ConfigException(CloudTexts.SettingsNoDefault.With(new TextValue("name", named)), CoreTexts.SettingsFixHint.With());
        }

        return new ProfileSettings(profiles, named);
    }

    private static TenantProfile Profile(SettingsTable item)
    {
        string name = item.Key;
        if (!NameShape().IsMatch(name))
        {
            throw new ConfigException(CloudTexts.SettingsBadName.With(new TextValue("name", name)), CloudTexts.SettingsBadNameHint.With());
        }

        item.AllowOnly(ProfileKeys, CliOnlyKeys);
        string tenant = item.Id("tenant_id") ?? item.Required("tenant_id");
        SignInMethod auth = Method(item);
        string? client = item.Id("client_id");
        if (auth == SignInMethod.Interactive && client is null)
        {
            throw new ConfigException(CloudTexts.SettingsClientNeeded.With(new TextValue("profile", name)), CloudTexts.SettingsClientNeededHint.With());
        }

        Cloud cloud = CloudOf(item);
        return new TenantProfile(name, tenant, auth, cloud)
        {
            ClientId = client,
            SubscriptionId = item.Id("subscription_id"),
            Description = item.Text("description"),
            KeepSignIn = item.Flag("keep_sign_in") ?? true,
            Workspace = WorkspaceOf(item),
            Vaults = VaultsOf(item, cloud),
        };
    }

    // The CLI's workspace, or its older workspace_id: either of a workspace's three names.
    private static WorkspaceRef? WorkspaceOf(SettingsTable item)
    {
        string key = item.Text("workspace") is not null ? "workspace" : "workspace_id";
        if (item.Text(key) is not { } text)
        {
            return null;
        }

        try
        {
            return WorkspaceRef.Parse(text);
        }
        catch (InputException)
        {
            throw new ConfigException(
                CloudTexts.SettingsBadWorkspace.With(new TextValue("profile", item.Key), new TextValue("key", key), new TextValue("value", text)),
                CloudTexts.WorkspaceHint.With());
        }
    }

    // The vaults the Expiry page reads, each checked now so a wrong one is found when the file is read.
    private static IReadOnlyList<string> VaultsOf(SettingsTable item, Cloud cloud)
    {
        IReadOnlyList<string> vaults = item.TextList("vaults") ?? [];
        foreach (string vault in vaults)
        {
            try
            {
                _ = KeyVaultApi.Address(vault, cloud);
            }
            catch (InputException error)
            {
                throw new ConfigException(
                    CloudTexts.SettingsBadVault.With(new TextValue("profile", item.Key), new TextValue("value", vault)),
                    error.Hint ?? CloudTexts.VaultNameHint.With());
            }
        }

        return [.. vaults.Select(vault => vault.Trim())];
    }

    private static SignInMethod Method(SettingsTable item)
    {
        string? word = item.Text("auth");
        if (word is not null && CliOnlyMethods.Contains(word))
        {
            throw new ConfigException(
                CloudTexts.SettingsAuthNotHere.With(new TextValue("profile", item.Key), new TextValue("auth", word)),
                CloudTexts.SettingsAuthNotHereHint.With());
        }

        return item.OneOf("auth", Methods) == "interactive" ? SignInMethod.Interactive : SignInMethod.AzureCli;
    }

    private static Cloud CloudOf(SettingsTable item)
    {
        string name = item.OneOf("cloud", [.. Cloud.All.Select(cloud => cloud.Name)]) ?? Cloud.Public.Name;
        return Cloud.All.First(cloud => cloud.Name == name);
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]{0,63}\\z")]
    private static partial Regex NameShape();
}
