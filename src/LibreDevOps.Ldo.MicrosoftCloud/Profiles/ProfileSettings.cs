using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Profiles;

/// <summary>
/// The profiles the app can open, from its settings file. A profile's keys are the CLI's own
/// (tenant_id, auth, cloud, client_id, subscription_id, description), so one reads the same in
/// both; keys only the CLI uses are let be, and any other is refused, so a typo fails loudly.
/// The file never holds a secret.
/// </summary>
/// <param name="Profiles">The profiles, in the file's order.</param>
/// <param name="DefaultProfile">The name of the profile to open, or null for the first.</param>
public sealed partial record ProfileSettings(IReadOnlyList<TenantProfile> Profiles, string? DefaultProfile)
{
    private static readonly string[] RootKeys = ["default_profile", "profiles"];
    private static readonly string[] ProfileKeys = ["tenant_id", "auth", "cloud", "client_id", "subscription_id", "description", "keep_sign_in"];

    // The CLI's own keys, for what the app does not do yet: copied across, they do no harm.
    private static readonly string[] CliOnlyKeys = ["workspace", "workspace_id", "mde_url", "token_cache"];
    private static readonly string[] CliOnlyMethods = ["device-code", "client-secret", "workload-identity", "managed-identity"];

    /// <summary>Settings with no profile in them.</summary>
    public static ProfileSettings Empty { get; } = new([], null);

    /// <summary>The profile to open: the one named as the default, else the first, else none.</summary>
    public TenantProfile? Default => Profiles.FirstOrDefault(profile => profile.Name == DefaultProfile) ?? (Profiles.Count > 0 ? Profiles[0] : null);

    /// <summary>Reads the settings file. A file that is not there holds no profiles.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ConfigException">The file cannot be read, or what it says cannot be used.</exception>
    public static ProfileSettings Load(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return Empty;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ConfigException(CloudTexts.SettingsUnreadable.With(new TextValue("path", path), new TextValue("problem", error.Message)), CloudTexts.SettingsUnreadableHint.With());
        }

        return Parse(text, path);
    }

    /// <summary>Reads settings from their text.</summary>
    /// <param name="json">The text.</param>
    /// <param name="path">Where it came from, to name in a problem.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ConfigException">What it says cannot be used.</exception>
    public static ProfileSettings Parse(string json, string path)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException error)
        {
            throw new ConfigException(CloudTexts.SettingsUnreadable.With(new TextValue("path", path), new TextValue("problem", error.Message)), CloudTexts.SettingsUnreadableHint.With());
        }

        using (document)
        {
            JsonElement root = Object(document.RootElement, CloudTexts.SettingsWhole.With().ToString(), path);
            Known(root, RootKeys, [], path);
            List<TenantProfile> profiles = [];
            if (root.TryGetProperty("profiles", out JsonElement map))
            {
                foreach (JsonProperty entry in Object(map, "profiles", path).EnumerateObject())
                {
                    if (profiles.Any(profile => profile.Name == entry.Name))
                    {
                        throw Wrong(CloudTexts.SettingsTwice.With(new TextValue("profile", entry.Name)));
                    }

                    profiles.Add(Profile(entry.Name, entry.Value, path));
                }
            }

            string? named = root.TryGetProperty("default_profile", out JsonElement choice) ? Text(choice, "settings", "default_profile") : null;
            if (named is not null && profiles.All(profile => profile.Name != named))
            {
                throw Wrong(CloudTexts.SettingsNoDefault.With(new TextValue("name", named)));
            }

            return new ProfileSettings(profiles, named);
        }
    }

    private static TenantProfile Profile(string name, JsonElement item, string path)
    {
        if (!NameShape().IsMatch(name))
        {
            throw new ConfigException(CloudTexts.SettingsBadName.With(new TextValue("name", name)), CloudTexts.SettingsBadNameHint.With());
        }

        Known(Object(item, name, path), ProfileKeys, CliOnlyKeys, path);
        string tenant = GuidOf(item, name, "tenant_id") ?? throw Wrong(CloudTexts.SettingsMissing.With(new TextValue("profile", name), new TextValue("key", "tenant_id")));
        SignInMethod auth = Method(item, name);
        string? client = GuidOf(item, name, "client_id");
        if (auth == SignInMethod.Interactive && client is null)
        {
            throw new ConfigException(CloudTexts.SettingsClientNeeded.With(new TextValue("profile", name)), CloudTexts.SettingsClientNeededHint.With());
        }

        return new TenantProfile(name, tenant, auth, CloudOf(item, name))
        {
            ClientId = client,
            SubscriptionId = GuidOf(item, name, "subscription_id"),
            Description = Optional(item, name, "description"),
            KeepSignIn = Flag(item, name, "keep_sign_in") ?? true,
        };
    }

    private static SignInMethod Method(JsonElement item, string profile) => Optional(item, profile, "auth") switch
    {
        null or "azure-cli" => SignInMethod.AzureCli,
        "interactive" => SignInMethod.Interactive,
        string other when CliOnlyMethods.Contains(other) => throw new ConfigException(
            CloudTexts.SettingsAuthNotHere.With(new TextValue("profile", profile), new TextValue("auth", other)),
            CloudTexts.SettingsAuthNotHereHint.With()),
        _ => throw Shape(profile, "auth", "azure-cli or interactive"),
    };

    private static Cloud CloudOf(JsonElement item, string profile)
    {
        string name = Optional(item, profile, "cloud") ?? Cloud.Public.Name;
        return Cloud.All.FirstOrDefault(cloud => cloud.Name == name) ?? throw Shape(profile, "cloud", "public, usgov or china");
    }

    // Written as .NET writes a GUID, in lower case, whatever case the file used.
    private static string? GuidOf(JsonElement item, string profile, string key)
    {
        string? text = Optional(item, profile, key);
        return text switch
        {
            null => null,
            _ when Guids.IsGuid(text) => Guid.Parse(text.Trim(), CultureInfo.InvariantCulture).ToString("D", CultureInfo.InvariantCulture),
            _ => throw Shape(profile, key, "a GUID"),
        };
    }

    private static string? Optional(JsonElement item, string profile, string key) =>
        item.TryGetProperty(key, out JsonElement value) ? Text(value, profile, key) : null;

    private static string Text(JsonElement value, string profile, string key) =>
        value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : throw Shape(profile, key, "text");

    private static bool? Flag(JsonElement item, string profile, string key)
    {
        if (!item.TryGetProperty(key, out JsonElement value))
        {
            return null;
        }

        return value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : throw Shape(profile, key, "true or false");
    }

    private static JsonElement Object(JsonElement item, string what, string path) => item.ValueKind == JsonValueKind.Object
        ? item
        : throw Wrong(CloudTexts.SettingsNotObject.With(new TextValue("what", what), new TextValue("path", path)));

    private static void Known(JsonElement item, string[] keys, string[] letBe, string path)
    {
        foreach (JsonProperty field in item.EnumerateObject().Where(field => !keys.Contains(field.Name) && !letBe.Contains(field.Name)))
        {
            throw new ConfigException(CloudTexts.SettingsUnknownKey.With(new TextValue("path", path), new TextValue("key", field.Name)), CloudTexts.SettingsUnknownKeyHint.With());
        }
    }

    private static ConfigException Shape(string profile, string key, string shape) =>
        Wrong(CloudTexts.SettingsBadField.With(new TextValue("profile", profile), new TextValue("key", key), new TextValue("shape", shape)));

    private static ConfigException Wrong(Phrase what) => new(what, CloudTexts.SettingsFixHint.With());

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$")]
    private static partial Regex NameShape();
}
