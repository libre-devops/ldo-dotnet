using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Intune;

/// <summary>Reads the devices Intune manages through Graph. It only reads.</summary>
/// <param name="graph">Microsoft Graph.</param>
/// <param name="signIn">How the profile signs in, for the hint a refusal is given; the Azure CLI, the settings' own default, when not said.</param>
public sealed class ManagedDeviceReader(ApiClient graph, SignInMethod signIn = SignInMethod.AzureCli)
{
    private const string Path = "/v1.0/deviceManagement/managedDevices";
    private const string NextLink = "@odata.nextLink";

    /// <summary>The managed devices with a name, else its first label, the most recently synced first.</summary>
    /// <param name="name">A host name or FQDN.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The devices, or none.</returns>
    /// <exception cref="InputException">It is not a device name.</exception>
    public async Task<IReadOnlyList<ManagedDevice>> FindAsync(string name, CancellationToken cancellationToken)
    {
        foreach (string candidate in MachineNames.Candidates(name))
        {
            IReadOnlyList<ManagedDevice> named = await ListAsync($"deviceName eq {MachineNames.Quoted(candidate)}", cancellationToken).ConfigureAwait(false);
            if (named.Count > 0)
            {
                return named;
            }
        }

        return [];
    }

    private async Task<IReadOnlyList<ManagedDevice>> ListAsync(string filter, CancellationToken cancellationToken)
    {
        try
        {
            PagedItems read = await graph.ListAsync(new ReadRequest(Path, Path, [new("$filter", filter), new("$select", ManagedDevice.Select)]), NextLink, cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Select(ManagedDevice.Read).OrderByDescending(device => device.LastSync ?? DateTimeOffset.MinValue)];
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, Refusals.ScopeHint(signIn, CloudTexts.IntuneHintScope, CloudTexts.IntuneHintScopeApp).With());
        }
    }
}
