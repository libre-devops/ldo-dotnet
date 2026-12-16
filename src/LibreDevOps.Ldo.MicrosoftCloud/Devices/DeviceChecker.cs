using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Devices;

/// <summary>
/// Checks a list of devices against what is expected of them, as <c>ldo devices check</c> does:
/// each device is looked up only in the services its checks need, several at once, and each
/// Entra group's devices are read once a pass rather than once a device. A refusal (401 or 403)
/// ends the check, since every device would fail the same way; anything else that fails for one
/// device is that device's error. It only reads.
/// </summary>
/// <param name="entra">Reads Entra's devices.</param>
/// <param name="groups">Reads Entra's groups.</param>
/// <param name="defender">Reads Defender's devices.</param>
/// <param name="intune">Reads Intune.</param>
public sealed class DeviceChecker(EntraDeviceReader entra, EntraGroupReader groups, MachineReader defender, ManagedDeviceReader intune)
{
    /// <summary>How many devices are looked up at once.</summary>
    public const int AtOnce = 8;

    /// <summary>One pass over the devices, in the order given.</summary>
    /// <param name="names">The devices' names.</param>
    /// <param name="expectations">What each should be.</param>
    /// <param name="cancellationToken">Stops the pass.</param>
    /// <returns>Each device's checks.</returns>
    /// <exception cref="InputException">A name is not a device name, there are too many, a group cannot be told, or nothing is asked.</exception>
    public async Task<IReadOnlyList<DeviceCheckReport>> CheckAsync(IReadOnlyList<string> names, DeviceExpectations expectations, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(expectations);
        expectations.RequireSome();
        if (names.Count > MachineNames.Most)
        {
            throw new InputException(CloudTexts.MachineTooMany.With(new TextValue("count", names.Count), new TextValue("most", MachineNames.Most)));
        }

        foreach (string name in names)
        {
            _ = MachineNames.Host(name);
        }

        Dictionary<string, IReadOnlySet<string>> members = await MembersAsync(expectations.Groups, cancellationToken).ConfigureAwait(false);
        using SemaphoreSlim gate = new(AtOnce);
        return await Task.WhenAll(names.Select(name => CheckOneAsync(name, expectations, members, gate, cancellationToken))).ConfigureAwait(false);
    }

    // Each group's devices, by its reference as given: read once for the whole pass.
    private async Task<Dictionary<string, IReadOnlySet<string>>> MembersAsync(IReadOnlyList<string> references, CancellationToken cancellationToken)
    {
        Dictionary<string, IReadOnlySet<string>> members = new(StringComparer.Ordinal);
        foreach (string reference in references)
        {
            EntraGroup group = await groups.FindAsync(reference, cancellationToken).ConfigureAwait(false);
            members[reference] = await groups.DeviceIdsAsync(group, cancellationToken).ConfigureAwait(false);
        }

        return members;
    }

    private async Task<DeviceCheckReport> CheckOneAsync(string name, DeviceExpectations expectations, Dictionary<string, IReadOnlySet<string>> members, SemaphoreSlim gate, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Found<IReadOnlyList<EntraDevice>> inEntra = expectations.NeedsEntra ? await GuardedAsync(() => entra.FindAsync(name, cancellationToken)).ConfigureAwait(false) : Found<IReadOnlyList<EntraDevice>>.None;
            Found<MachineLookup> inDefender = expectations.NeedsDefender ? await GuardedAsync(() => defender.FindAsync(name, cancellationToken)).ConfigureAwait(false) : Found<MachineLookup>.None;
            Found<IReadOnlyList<ManagedDevice>> inIntune = expectations.NeedsIntune ? await GuardedAsync(() => intune.FindAsync(name, cancellationToken)).ConfigureAwait(false) : Found<IReadOnlyList<ManagedDevice>>.None;
            return new DeviceCheckReport(name, DeviceJudge.Outcomes(expectations, inEntra, inDefender, inIntune, members));
        }
        finally
        {
            gate.Release();
        }
    }

    // A lookup that failed for this device alone is its error; a refusal ends the whole check.
    private static async Task<Found<T>> GuardedAsync<T>(Func<Task<T>> read)
        where T : class
    {
        try
        {
            return new Found<T>(await read().ConfigureAwait(false), null);
        }
        catch (ApiException error) when (error.Status is not (401 or 403))
        {
            Problem problem = Problem.From(error);
            return new Found<T>(null, problem.Text);
        }
    }
}

/// <summary>What one service held for a device, or why it could not be read.</summary>
/// <typeparam name="T">What it holds.</typeparam>
/// <param name="Value">What was found, or null.</param>
/// <param name="Error">Why it could not be read, or null.</param>
internal sealed record Found<T>(T? Value, string? Error)
    where T : class
{
    public static Found<T> None { get; } = new(null, null);
}
