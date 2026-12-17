using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>A client secret or certificate on an app registration or a service principal: its dates, never its value.</summary>
/// <param name="Owner">What holds it.</param>
/// <param name="OwnerName">The app's display name.</param>
/// <param name="OwnerId">The app registration's or service principal's object id.</param>
/// <param name="AppId">The app's client id.</param>
/// <param name="Kind">A secret or a certificate.</param>
/// <param name="Name">Its description; empty when it has none.</param>
/// <param name="Hint">The first characters of a secret, which Entra keeps to tell secrets apart; empty for a certificate.</param>
/// <param name="KeyId">Its own id.</param>
/// <param name="Starts">When it may first be used.</param>
/// <param name="Ends">When it ends; null when Entra gives no end.</param>
public sealed record AppCredential(
    CredentialOwner Owner,
    string OwnerName,
    string OwnerId,
    string AppId,
    AppCredentialKind Kind,
    string Name,
    string Hint,
    string KeyId,
    DateTimeOffset? Starts,
    DateTimeOffset? Ends)
{
    /// <summary>The fields an app registration or service principal is read with.</summary>
    public const string Select = "id,appId,displayName,passwordCredentials,keyCredentials";

    /// <summary>Gives the whole days until it ends, as the other ldo tools count them: below zero once it has, null when it has no end.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>The days.</returns>
    public int? DaysLeft(DateTimeOffset now) => Ends is { } ends ? (int)Math.Floor((ends - now).TotalDays) : null;

    /// <summary>Reads every secret and certificate on an app registration or a service principal as Graph gives it.</summary>
    /// <param name="owner">Which of the two it is.</param>
    /// <param name="item">It, as Graph gives it.</param>
    /// <returns>Its credentials, secrets first.</returns>
    public static IEnumerable<AppCredential> Read(CredentialOwner owner, JsonElement item)
    {
        string name = JsonFields.Text(item, "displayName");
        string id = JsonFields.Text(item, "id");
        string appId = JsonFields.Text(item, "appId");
        return Credentials(item, "passwordCredentials", AppCredentialKind.Secret)
            .Concat(Credentials(item, "keyCredentials", AppCredentialKind.Certificate))
            .Select(entry => new AppCredential(
                owner,
                name,
                id,
                appId,
                entry.Kind,
                JsonFields.Text(entry.Item, "displayName"),
                JsonFields.Text(entry.Item, "hint"),
                JsonFields.Text(entry.Item, "keyId"),
                JsonFields.When(entry.Item, "startDateTime"),
                JsonFields.When(entry.Item, "endDateTime")));
    }

    private static IEnumerable<(AppCredentialKind Kind, JsonElement Item)> Credentials(JsonElement item, string field, AppCredentialKind kind) =>
        JsonFields.Items(item, field).Where(entry => entry.ValueKind == JsonValueKind.Object).Select(entry => (kind, entry));
}
