using System.Buffers;
using System.Text;
using System.Text.Json;

namespace LibreDevOps.Ldo.App.Welcome;

/// <summary>What a person gives the welcome page's form: enough for one profile, and a Jira site if they use one.</summary>
/// <param name="Profile">The profile's name.</param>
/// <param name="Tenant">The tenant's id.</param>
/// <param name="Browser">Whether it signs in through a browser rather than the Azure CLI.</param>
/// <param name="ClientId">The app registration's client id, for a browser sign-in.</param>
/// <param name="Description">What the profile is, or empty.</param>
/// <param name="JiraSite">The Jira site, or empty for none.</param>
/// <param name="JiraEmail">The email the Jira token belongs to, or empty.</param>
public sealed record StarterAnswers(string Profile, string Tenant, bool Browser, string ClientId, string Description, string JiraSite, string JiraEmail);

/// <summary>
/// Writes a first settings file from the welcome page's answers, laid out as the CLI's config.
/// It writes what was given, trimmed, and leaves out what was not: the reader that opens the
/// app checks it, so the rules stay in one place.
/// </summary>
public static class StarterSettings
{
    /// <summary>The settings file's text for the answers.</summary>
    /// <param name="answers">The answers.</param>
    /// <returns>The JSON, indented.</returns>
    public static string Text(StarterAnswers answers)
    {
        ArgumentNullException.ThrowIfNull(answers);
        string name = answers.Profile.Trim();
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteStartObject("microsoft");
            json.WriteString("default_profile", name);
            json.WriteStartObject("profiles");
            json.WriteStartObject(name);
            Given(json, "tenant_id", answers.Tenant);
            json.WriteString("auth", answers.Browser ? "interactive" : "azure-cli");
            if (answers.Browser)
            {
                Given(json, "client_id", answers.ClientId);
            }

            Given(json, "description", answers.Description);
            json.WriteEndObject();
            json.WriteEndObject();
            json.WriteEndObject();
            if (answers.JiraSite.Trim().Length > 0 || answers.JiraEmail.Trim().Length > 0)
            {
                Atlassian(json, name, answers);
            }

            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan) + Environment.NewLine;
    }

    // The Jira site goes under the same name as the Microsoft profile: one name for one team.
    private static void Atlassian(Utf8JsonWriter json, string name, StarterAnswers answers)
    {
        json.WriteStartObject("atlassian");
        json.WriteString("default_profile", name);
        json.WriteStartObject("profiles");
        json.WriteStartObject(name);
        Given(json, "site", answers.JiraSite);
        Given(json, "email", answers.JiraEmail);
        json.WriteEndObject();
        json.WriteEndObject();
        json.WriteEndObject();
    }

    private static void Given(Utf8JsonWriter json, string key, string value)
    {
        string text = value.Trim();
        if (text.Length > 0)
        {
            json.WriteString(key, text);
        }
    }
}
