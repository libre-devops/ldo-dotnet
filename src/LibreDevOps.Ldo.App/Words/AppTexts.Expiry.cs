using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Expiry page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry ExpiryName = new("expiry.name", "Expiry");

    /// <summary>The commands it stands for.</summary>
    public static readonly TextEntry ExpiryPrompt = new("expiry.prompt", "$ ldo entra app-credentials; ldo keyvault expiry", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry ExpiryTitle = new("expiry.title", "Credential expiry");

    /// <summary>What it does.</summary>
    public static readonly TextEntry ExpiryIntro = new("expiry.intro", "The secrets and certificates the tenant's apps sign in with, and what the Key Vaults you name hold, soonest to end first, so each is renewed before something stops working. It reads dates, never a secret, and changes nothing.");

    /// <summary>The palette's entry.</summary>
    public static readonly TextEntry PaletteExpiry = new("palette.expiry", "Check credential expiry");

    /// <summary>The button.</summary>
    public static readonly TextEntry ExpiryRead = new("expiry.read", "Read credentials");

    /// <summary>The vaults box's label.</summary>
    public static readonly TextEntry ExpiryVaults = new("expiry.vaults", "Vaults");

    /// <summary>The vaults box's hint.</summary>
    public static readonly TextEntry ExpiryVaultsHint = new("expiry.vaults.hint", "Key Vault names or addresses, separated by commas");

    /// <summary>The choice to read service principals too.</summary>
    public static readonly TextEntry ExpiryPrincipals = new("expiry.principals", "Enterprise apps too (SAML signing certificates)");

    /// <summary>The filter's hint.</summary>
    public static readonly TextEntry ExpiryFilterHint = new("expiry.filter.hint", "Filter by app, vault or name");

    /// <summary>Before anything is read.</summary>
    public static readonly TextEntry ExpiryNotRead = new("expiry.not.read", "Read the tenant's app credentials, and what the vaults named hold.");

    /// <summary>The window chips.</summary>
    public static readonly TextEntry ExpiryWithin = new("expiry.within", "{count} day", "{count} days");

    /// <summary>The chip showing every credential.</summary>
    public static readonly TextEntry ExpiryAll = new("expiry.all", "All");

    /// <summary>How many were read, ended and ending, and shown.</summary>
    public static readonly TextEntry ExpiryCount = new("expiry.count", "{count} credential read: {ended} ended, {soon} end within {window}. {shown} shown.", "{count} credentials read: {ended} ended, {soon} end within {window}. {shown} shown.");

    /// <summary>The rail's mark.</summary>
    public static readonly TextEntry ExpiryMark = new("expiry.mark", "{count} credential ended or ending within {window}", "{count} credentials ended or ending within {window}");

    /// <summary>App credentials that could not be read.</summary>
    public static readonly TextEntry ExpiryAppsFailed = new("expiry.apps.failed", "App credentials could not be read: {problem}");

    /// <summary>A vault that could not be read.</summary>
    public static readonly TextEntry ExpiryVaultFailed = new("expiry.vault.failed", "{vault} could not be read: {problem}");

    /// <summary>Where an app registration's credential is.</summary>
    public static readonly TextEntry ExpirySourceApp = new("expiry.source.app", "App registration");

    /// <summary>Where a service principal's credential is.</summary>
    public static readonly TextEntry ExpirySourceEnterprise = new("expiry.source.enterprise", "Enterprise app");

    /// <summary>Where a vault's item is.</summary>
    public static readonly TextEntry ExpirySourceVault = new("expiry.source.vault", "Key Vault");

    /// <summary>A secret.</summary>
    public static readonly TextEntry ExpiryKindSecret = new("expiry.kind.secret", "Secret");

    /// <summary>A certificate.</summary>
    public static readonly TextEntry ExpiryKindCertificate = new("expiry.kind.certificate", "Certificate");

    /// <summary>A key.</summary>
    public static readonly TextEntry ExpiryKindKey = new("expiry.kind.key", "Key");

    /// <summary>A credential that has ended.</summary>
    public static readonly TextEntry ExpiryStateEnded = new("expiry.state.ended", "Ended");

    /// <summary>A credential ending within the window.</summary>
    public static readonly TextEntry ExpiryStateEnding = new("expiry.state.ending", "Ending");

    /// <summary>A credential ending after the window.</summary>
    public static readonly TextEntry ExpiryStateFine = new("expiry.state.fine", "Fine");

    /// <summary>A credential with no end.</summary>
    public static readonly TextEntry ExpiryStateNoEnd = new("expiry.state.no.end", "No end");

    /// <summary>A vault item that is turned off, so nothing can use it.</summary>
    public static readonly TextEntry ExpiryStateDisabled = new("expiry.state.disabled", "Disabled");

    /// <summary>Ending today.</summary>
    public static readonly TextEntry ExpiryLeftToday = new("expiry.left.today", "today");

    /// <summary>Days until it ends.</summary>
    public static readonly TextEntry ExpiryLeftIn = new("expiry.left.in", "in {count} day", "in {count} days");

    /// <summary>Days since it ended.</summary>
    public static readonly TextEntry ExpiryLeftAgo = new("expiry.left.ago", "{count} day ago", "{count} days ago");

    /// <summary>It never ends.</summary>
    public static readonly TextEntry ExpiryNever = new("expiry.never", "never");

    /// <summary>A secret with no description, named by its first characters.</summary>
    public static readonly TextEntry ExpiryHinted = new("expiry.hinted", "begins {hint}");

    /// <summary>A column.</summary>
    public static readonly TextEntry ExpiryColumnState = new("expiry.column.state", "State");

    /// <summary>A column.</summary>
    public static readonly TextEntry ExpiryColumnCredential = new("expiry.column.credential", "Credential");

    /// <summary>A column.</summary>
    public static readonly TextEntry ExpiryColumnEnds = new("expiry.column.ends", "Ends");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactWhere = new("expiry.fact.where", "Where");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactHeldBy = new("expiry.fact.held.by", "Held by");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactKind = new("expiry.fact.kind", "Kind");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactName = new("expiry.fact.name", "Name");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactEnds = new("expiry.fact.ends", "Ends");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactLeft = new("expiry.fact.left", "Left");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactStarts = new("expiry.fact.starts", "Starts");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactChanged = new("expiry.fact.changed", "Changed");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactEnabled = new("expiry.fact.enabled", "Enabled");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactContent = new("expiry.fact.content", "Content type");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactAppId = new("expiry.fact.app.id", "App id");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactObjectId = new("expiry.fact.object.id", "Object id");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactKeyId = new("expiry.fact.key.id", "Key id");

    /// <summary>A fact.</summary>
    public static readonly TextEntry ExpiryFactIdentifier = new("expiry.fact.identifier", "Identifier");

    /// <summary>Yes.</summary>
    public static readonly TextEntry ExpiryYes = new("expiry.yes", "Yes");

    /// <summary>No.</summary>
    public static readonly TextEntry ExpiryNo = new("expiry.no", "No");

    /// <summary>The copy button: an app's id, or a vault item's identifier.</summary>
    public static readonly TextEntry ExpiryCopyId = new("expiry.copy.id", "Copy id");

    /// <summary>After copying.</summary>
    public static readonly TextEntry ExpiryCopied = new("expiry.copied", "Copied.");
}
