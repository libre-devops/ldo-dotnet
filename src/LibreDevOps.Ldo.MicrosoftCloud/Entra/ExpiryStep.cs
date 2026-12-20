using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>
/// A runbook step that finds the app secrets and certificates, and the Key Vault secrets,
/// certificates and keys, that have ended or end within a number of days, soonest first,
/// changing nothing. Anything it finds needs a look: something is about to stop working. A
/// vault it cannot read is said beside the rest and counted in the summary, and makes the read
/// incomplete: it needs a look, and never found none. Apps it may not read fail the step, with
/// what reading them needs.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="apps">Reads the apps' credentials.</param>
/// <param name="vaults">Reads the vaults.</param>
/// <param name="vaultNames">The vaults to read, as the profile names them; none reads none.</param>
/// <param name="clock">Tells the time, to count the days left.</param>
/// <param name="dependsOn">The steps it waits for.</param>
/// <param name="days">How many days ahead counts as ending soon.</param>
/// <param name="servicePrincipals">Whether to read the enterprise apps (service principals) too.</param>
public sealed class ExpiryStep(
    string id,
    Phrase name,
    Phrase purpose,
    AppCredentialReader apps,
    KeyVaultReader vaults,
    IReadOnlyList<string> vaultNames,
    TimeProvider clock,
    IReadOnlyList<string> dependsOn,
    int days = 30,
    bool servicePrincipals = false)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Ends", "DaysLeft", "Kind", "Name", "Owner", "Source", "Id"];

    /// <summary>How many days ahead counts as ending soon.</summary>
    public int Days { get; } = days;

    /// <summary>Whether the enterprise apps (service principals) are read too.</summary>
    public bool ServicePrincipals { get; } = servicePrincipals;

    /// <summary>The vaults it reads.</summary>
    public IReadOnlyList<string> Vaults { get; } = vaultNames;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.ExpiryStepWithinLabel.With(), CloudTexts.ExpiryStepWithin.Format(new TextValue("window", CloudTexts.ExpiryStepDays.FormatCount(days)))),
        new StepFact(CloudTexts.ExpiryStepAppsLabel.With(), (servicePrincipals ? CloudTexts.ExpiryStepPrincipals : CloudTexts.ExpiryStepRegistrations).Format()),
        new StepFact(CloudTexts.ExpiryStepVaultsLabel.With(), vaultNames.Count > 0 ? string.Join(", ", vaultNames) : CloudTexts.ExpiryStepNoVaults.Format()),
        new StepFact(CloudTexts.HuntingExpect.With(), CloudTexts.ExpiryStepExpect.Format()),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        Task<IReadOnlyList<AppCredential>> appRead = apps.CredentialsAsync(ServicePrincipals, cancellationToken);
        Task<VaultItems> vaultRead = vaults.ReadAsync(Vaults, KeyVaultReader.AllKinds, cancellationToken);
        IReadOnlyList<AppCredential> credentials = await appRead.ConfigureAwait(false);
        VaultItems items = await vaultRead.ConfigureAwait(false);
        DateTimeOffset now = clock.GetUtcNow();
        TimeSpan window = TimeSpan.FromDays(Days);
        List<Found> found =
        [
            .. credentials.Where(credential => Soon(credential.Ends, now, window)).Select(credential => Found.Of(credential, now)),
            .. items.Items.Where(item => item.Enabled != false && Soon(item.Expires, now, window)).Select(item => Found.Of(item, now)),
        ];
        found.Sort((one, other) => one.Ends.CompareTo(other.Ends) is var order and not 0 ? order : string.CompareOrdinal(one.Name, other.Name));
        int ended = found.Count(row => row.Ends < now);
        StepFact[] failed = [.. items.Failed.Select(failure => new StepFact(CloudTexts.ExpiryStepVaultFailedLabel.With(), CloudTexts.ExpiryStepVaultFailed.Format(new TextValue("vault", failure.Vault), new TextValue("problem", Said(failure.Error)))))];
        TextValue within = new("window", CloudTexts.ExpiryStepDays.FormatCount(Days));
        TextValue[] counts = [within, new TextValue("ended", ended), new TextValue("ending", found.Count - ended)];

        // A vault that could not be read is in the summary too, since a Jira record carries the
        // summary and not the facts.
        TextValue unread = new("vaults", CloudTexts.ExpiryStepVaults.FormatCount(failed.Length));
        Phrase said = (found.Count, failed.Length) switch
        {
            (0, 0) => CloudTexts.ExpiryStepNone.With(within),
            (1, 0) => CloudTexts.ExpiryStepFoundOne.With(counts),
            (_, 0) => CloudTexts.ExpiryStepFoundMany.With([new TextValue("count", found.Count), .. counts]),
            (0, _) => CloudTexts.ExpiryStepPartNone.With(within, unread),
            (1, _) => CloudTexts.ExpiryStepPartOne.With([.. counts, unread]),
            _ => CloudTexts.ExpiryStepPartMany.With([new TextValue("count", found.Count), .. counts, unread]),
        };
        return new StepOutcome(said, failed, new StepTable(Columns, [.. found.Select(row => row.Cells)]), NeedsAttention: found.Count > 0, Incomplete: failed.Length > 0);
    }

    // Ended, or ends within the window, as the Expiry page counts it.
    private static bool Soon(DateTimeOffset? ends, DateTimeOffset now, TimeSpan window) => ends is { } at && at - now <= window;

    // What went wrong and what to do about it, as one line beside the vault.
    private static string Said(LdoException error) => error.Hint is { } hint ? $"{error.What} {hint}" : error.What.ToString();

    private static string When(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    // A row, kept with its end so the rows sort by it.
    private sealed record Found(DateTimeOffset Ends, string Name, IReadOnlyList<string> Cells)
    {
        public static Found Of(AppCredential credential, DateTimeOffset now)
        {
            DateTimeOffset ends = credential.Ends!.Value;
            string name = credential.Name.Length > 0 ? credential.Name : credential.Hint.Length > 0 ? credential.Hint : credential.KeyId;
            string owner = credential.OwnerName.Length > 0 ? credential.OwnerName : credential.AppId;
            return new Found(ends, name, [
                When(ends),
                credential.DaysLeft(now)!.Value.ToString(CultureInfo.InvariantCulture),
                credential.Kind == AppCredentialKind.Secret ? "secret" : "certificate",
                name,
                owner,
                credential.Owner == CredentialOwner.Application ? "app-registration" : "enterprise-app",
                credential.AppId]);
        }

        public static Found Of(VaultItem item, DateTimeOffset now)
        {
            DateTimeOffset ends = item.Expires!.Value;
            return new Found(ends, item.Name, [
                When(ends),
                item.DaysLeft(now)!.Value.ToString(CultureInfo.InvariantCulture),
                item.Kind switch { VaultItemKind.Secret => "secret", VaultItemKind.Certificate => "certificate", VaultItemKind.Key or _ => "key" },
                item.Name,
                item.Vault,
                "key-vault",
                item.Id]);
        }
    }
}
