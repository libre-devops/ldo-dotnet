using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// Reads devices from Defender for Endpoint: one looked up by name (its FQDN, then its short
/// name, then any device whose first label is that name), one by its id, or those not seen for
/// a while. It only reads.
/// </summary>
public sealed partial class MachineReader
{
    private const string Path = "/api/machines";
    private const string NextLink = "@odata.nextLink";
    private readonly ApiClient? defender;
    private readonly string cloud;
    private readonly TimeProvider clock;

    internal MachineReader(ApiClient? defender, string cloud, TimeProvider clock)
    {
        this.defender = defender;
        this.cloud = cloud;
        this.clock = clock;
    }

    /// <summary>Looks a device up by name: its FQDN, then its short name, then any device whose first label is the name.</summary>
    /// <param name="name">The name, as typed.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>What was found, the record seen last first.</returns>
    /// <exception cref="InputException">It is not a device name.</exception>
    public async Task<MachineLookup> FindAsync(string name, CancellationToken cancellationToken)
    {
        IReadOnlyList<string> candidates = MachineNames.Candidates(name);
        foreach (string candidate in candidates)
        {
            IReadOnlyList<Machine> named = await ListAsync($"computerDnsName eq {MachineNames.Quoted(candidate)}", cancellationToken).ConfigureAwait(false);
            if (named.Count > 0)
            {
                return new MachineLookup(name, candidate, NewestFirst(named));
            }
        }

        // A short name finds nothing when Defender knows the device by its FQDN: web01 finds
        // web01.corp.example, never web010.corp.example.
        string full = candidates[0];
        if (full.Contains('.', StringComparison.Ordinal))
        {
            return new MachineLookup(name, null, []);
        }

        IReadOnlyList<Machine> starting = await ListAsync($"startswith(computerDnsName,{MachineNames.Quoted(full + ".")})", cancellationToken).ConfigureAwait(false);
        List<Machine> same = [.. starting.Where(machine => string.Equals(MachineNames.FirstLabel(machine.Name), full, StringComparison.OrdinalIgnoreCase))];
        return same.Count == 0 ? new MachineLookup(name, null, []) : new MachineLookup(name, NewestFirst(same)[0].Name, NewestFirst(same));
    }

    /// <summary>Looks each device up by name, in order. Every name is checked before any is read.</summary>
    /// <param name="names">The names.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>What was found for each.</returns>
    /// <exception cref="InputException">A name is not a device name, or there are more than <see cref="MachineNames.Most" />.</exception>
    public async Task<IReadOnlyList<MachineLookup>> FindManyAsync(IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(names);
        if (names.Count > MachineNames.Most)
        {
            throw new InputException(CloudTexts.MachineTooMany.With(new TextValue("count", names.Count), new TextValue("most", MachineNames.Most)));
        }

        foreach (string name in names)
        {
            _ = MachineNames.Host(name);
        }

        List<MachineLookup> found = [];
        foreach (string name in names)
        {
            found.Add(await FindAsync(name, cancellationToken).ConfigureAwait(false));
        }

        return found;
    }

    /// <summary>One device by its Defender id.</summary>
    /// <param name="id">The id: 40 hex characters.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The device.</returns>
    /// <exception cref="InputException">It is not a Defender id.</exception>
    /// <exception cref="NotFoundException">No device has it.</exception>
    public async Task<Machine> ReadAsync(string id, CancellationToken cancellationToken)
    {
        string checkedId = Id(id);
        try
        {
            ApiResponse answer = await Client().GetAsync(new ReadRequest(Path + "/{id}", $"{Path}/{checkedId}", null), cancellationToken).ConfigureAwait(false);
            return Machine.Read(answer.Body);
        }
        catch (ApiException error) when (error.Status == 404)
        {
            throw new NotFoundException(CloudTexts.MachineNotFound.With(new TextValue("id", checkedId)));
        }
        catch (ApiException error) when (NeedsScopeHint(error))
        {
            throw Explained(error);
        }
    }

    /// <summary>The devices not seen for a while, the one silent longest first. The filter runs in Defender, so only those come back.</summary>
    /// <param name="olderThan">How long since they were last seen: a day at least.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The devices.</returns>
    public async Task<IReadOnlyList<Machine>> StaleAsync(TimeSpan olderThan, CancellationToken cancellationToken)
    {
        if (olderThan < TimeSpan.FromDays(1))
        {
            throw new ArgumentOutOfRangeException(nameof(olderThan), "A device is stale after a day at least.");
        }

        DateTimeOffset cutoff = clock.GetUtcNow() - olderThan;
        IReadOnlyList<Machine> stale = await ListAsync($"lastSeen lt {cutoff.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)}", cancellationToken).ConfigureAwait(false);
        return [.. stale.OrderBy(machine => machine.LastSeen ?? DateTimeOffset.MinValue)];
    }

    /// <summary>A Defender machine id, checked: 40 hex characters.</summary>
    /// <param name="id">The id as given.</param>
    /// <returns>The id, trimmed.</returns>
    /// <exception cref="InputException">It is not one.</exception>
    public static string Id(string id)
    {
        string trimmed = (id ?? string.Empty).Trim();
        return trimmed.Length == 40 && trimmed.All(char.IsAsciiHexDigit)
            ? trimmed
            : throw new InputException(CloudTexts.MachineIdBad.With(new TextValue("id", id ?? string.Empty)));
    }

    /// <summary>The records the one seen last first.</summary>
    /// <param name="machines">The records.</param>
    /// <returns>Them, ordered.</returns>
    public static IReadOnlyList<Machine> NewestFirst(IEnumerable<Machine> machines) =>
        [.. machines.OrderByDescending(machine => machine.LastSeen ?? DateTimeOffset.MinValue)];

    private async Task<IReadOnlyList<Machine>> ListAsync(string filter, CancellationToken cancellationToken)
    {
        try
        {
            PagedItems read = await Client().ListAsync(new ReadRequest(Path, Path, [new("$filter", filter)]), NextLink, cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Select(Machine.Read)];
        }
        catch (ApiException error) when (error.Status == 404)
        {
            // Defender answers a list with no recent device in it with 404.
            return [];
        }
        catch (ApiException error) when (NeedsScopeHint(error))
        {
            throw Explained(error);
        }
    }

    private ApiClient Client() =>
        defender ?? throw new ConfigException(CloudTexts.DefenderNoCloud.With(new TextValue("cloud", cloud)), CloudTexts.DefenderNoCloudHint.With());

    // A demand for a stronger sign-in, or a suspended service, says more than the permission.
    private static bool NeedsScopeHint(ApiException error) =>
        error.Status is 401 or 403 && error.Challenge is null && error.Hint?.Code is not "http.hint.suspended";

    private static ApiException Explained(ApiException error) =>
        new(error.What, CloudTexts.MachineHintScope.With(), error)
        {
            Api = error.Api,
            Status = error.Status,
            ServiceCode = error.ServiceCode,
            RequestId = error.RequestId,
        };
}
