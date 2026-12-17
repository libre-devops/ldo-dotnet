using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>Reads the secrets and certificates apps sign in with, so those ending soon are found before something stops working.</summary>
/// <param name="graph">The profile's Graph client.</param>
public sealed class AppCredentialReader(ApiClient graph)
{
    private const string Applications = "/v1.0/applications";
    private const string Principals = "/v1.0/servicePrincipals";
    private const string NextLink = "@odata.nextLink";

    /// <summary>Reads every secret and certificate on the tenant's app registrations, and on its service principals when asked.</summary>
    /// <param name="servicePrincipals">Whether to read service principals (enterprise apps) too, such as their SAML signing certificates.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The credentials, app registrations first, each by app name.</returns>
    /// <exception cref="ApiException">Graph would not give them; a refusal says what reading them needs.</exception>
    public async Task<IReadOnlyList<AppCredential>> CredentialsAsync(bool servicePrincipals, CancellationToken cancellationToken)
    {
        List<AppCredential> found = [.. await ReadAsync(Applications, CredentialOwner.Application, cancellationToken).ConfigureAwait(false)];
        if (servicePrincipals)
        {
            found.AddRange(await ReadAsync(Principals, CredentialOwner.ServicePrincipal, cancellationToken).ConfigureAwait(false));
        }

        return found;
    }

    private async Task<IEnumerable<AppCredential>> ReadAsync(string path, CredentialOwner owner, CancellationToken cancellationToken)
    {
        try
        {
            PagedItems read = await graph.ListAsync(new ReadRequest(path, path, [new("$select", AppCredential.Select), new("$top", "999")]), NextLink, cancellationToken).ConfigureAwait(false);
            return read.Items
                .SelectMany(item => AppCredential.Read(owner, item))
                .OrderBy(credential => credential.OwnerName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(credential => credential.OwnerId, StringComparer.Ordinal);
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, CloudTexts.AppCredentialsHintScope.With());
        }
    }
}
