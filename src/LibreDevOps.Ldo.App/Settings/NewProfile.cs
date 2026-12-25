namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// A profile a person is adding through a form: the welcome page's first one, or another one from
/// the Settings page. Both write the same keys, in the same order, from these answers.
/// </summary>
/// <param name="Name">The profile's name.</param>
/// <param name="Tenant">The tenant's id.</param>
/// <param name="Browser">Whether it signs in through a browser rather than the Azure CLI.</param>
/// <param name="ClientId">The app registration's client id, for a browser sign-in.</param>
/// <param name="Description">What the profile is, or empty.</param>
public sealed record NewProfile(string Name, string Tenant, bool Browser, string ClientId, string Description)
{
    /// <summary>The profile's keys and values, trimmed, leaving out what was not given: the reader then says what is missing.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Fields
    {
        get
        {
            List<KeyValuePair<string, string>> fields = [];
            Given(fields, "tenant_id", Tenant);
            fields.Add(new("auth", Browser ? "interactive" : "azure-cli"));
            if (Browser)
            {
                Given(fields, "client_id", ClientId);
            }

            Given(fields, "description", Description);
            return fields;
        }
    }

    private static void Given(List<KeyValuePair<string, string>> fields, string key, string value)
    {
        string text = value.Trim();
        if (text.Length > 0)
        {
            fields.Add(new(key, text));
        }
    }
}
