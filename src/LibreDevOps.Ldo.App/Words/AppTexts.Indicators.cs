using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Indicators page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry IndicatorsName = new("indicators.name", "Indicators");

    /// <summary>The page's prompt.</summary>
    public static readonly TextEntry IndicatorsPrompt = new("indicators.prompt", "$ ldo xdr indicators", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry IndicatorsTitle = new("indicators.title", "Custom indicators in Defender for Endpoint");

    /// <summary>The page's introduction.</summary>
    public static readonly TextEntry IndicatorsIntro = new("indicators.intro", "What Defender for Endpoint is told to block, allow, warn on or audit, the newest first. Choose one to see the rest of it. Nothing here changes an indicator.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteIndicators = new("palette.indicators", "Read the custom indicators in Defender for Endpoint");

    /// <summary>The read button.</summary>
    public static readonly TextEntry IndicatorsRead = new("indicators.read", "Read indicators");

    /// <summary>Before a read.</summary>
    public static readonly TextEntry IndicatorsNotRead = new("indicators.not.read", "Read the tenant's custom indicators.");

    /// <summary>The filter's hint.</summary>
    public static readonly TextEntry IndicatorsFilterHint = new("indicators.filter.hint", "Filter by value, title or who made it");

    /// <summary>The types' label.</summary>
    public static readonly TextEntry IndicatorsTypeLabel = new("indicators.type.label", "Type");

    /// <summary>Every type.</summary>
    public static readonly TextEntry IndicatorsTypeAll = new("indicators.type.all", "All");

    /// <summary>File hashes.</summary>
    public static readonly TextEntry IndicatorsTypeFiles = new("indicators.type.files", "Files");

    /// <summary>IP addresses.</summary>
    public static readonly TextEntry IndicatorsTypeAddresses = new("indicators.type.addresses", "Addresses");

    /// <summary>Domains.</summary>
    public static readonly TextEntry IndicatorsTypeDomains = new("indicators.type.domains", "Domains");

    /// <summary>URLs.</summary>
    public static readonly TextEntry IndicatorsTypeUrls = new("indicators.type.urls", "URLs");

    /// <summary>Certificates.</summary>
    public static readonly TextEntry IndicatorsTypeCertificates = new("indicators.type.certificates", "Certificates");

    /// <summary>One IP address.</summary>
    public static readonly TextEntry IndicatorsTypeAddress = new("indicators.type.address", "IP address");

    /// <summary>One domain.</summary>
    public static readonly TextEntry IndicatorsTypeDomain = new("indicators.type.domain", "Domain");

    /// <summary>One certificate.</summary>
    public static readonly TextEntry IndicatorsTypeCertificate = new("indicators.type.certificate", "Certificate");

    /// <summary>What was read and is shown.</summary>
    public static readonly TextEntry IndicatorsCount = new("indicators.count", "{count} indicator: {block} block, {allow} allow, {expired} expired. {shown} shown.", "{count} indicators: {block} block, {allow} allow, {expired} expired. {shown} shown.");

    /// <summary>The rail's mark.</summary>
    public static readonly TextEntry IndicatorsMark = new("indicators.mark", "{count} indicator expires within a week", "{count} indicators expire within a week");

    /// <summary>The type column and fact.</summary>
    public static readonly TextEntry IndicatorsType = new("indicators.type", "Type");

    /// <summary>The indicator column.</summary>
    public static readonly TextEntry IndicatorsIndicator = new("indicators.indicator", "Indicator");

    /// <summary>The action column and fact.</summary>
    public static readonly TextEntry IndicatorsAction = new("indicators.action", "Action");

    /// <summary>The expires column and fact.</summary>
    public static readonly TextEntry IndicatorsExpires = new("indicators.expires", "Expires");

    /// <summary>No expiry.</summary>
    public static readonly TextEntry IndicatorsNever = new("indicators.never", "Never");

    /// <summary>Expired.</summary>
    public static readonly TextEntry IndicatorsExpired = new("indicators.expired", "Expired {ago}");

    /// <summary>Hours left.</summary>
    public static readonly TextEntry IndicatorsLeftHours = new("indicators.left.hours", "In {hours} h");

    /// <summary>Days left.</summary>
    public static readonly TextEntry IndicatorsLeftDays = new("indicators.left.days", "In {days} d");

    /// <summary>Between a time and who.</summary>
    public static readonly TextEntry IndicatorsBy = new("indicators.by", " by ", kind: TextKind.Decoration);

    /// <summary>The severity fact.</summary>
    public static readonly TextEntry IndicatorsFactSeverity = new("indicators.fact.severity", "Severity");

    /// <summary>The alert fact.</summary>
    public static readonly TextEntry IndicatorsFactAlert = new("indicators.fact.alert", "Alerts");

    /// <summary>Raises an alert.</summary>
    public static readonly TextEntry IndicatorsAlertYes = new("indicators.alert.yes", "Raises an alert");

    /// <summary>Raises none.</summary>
    public static readonly TextEntry IndicatorsAlertNo = new("indicators.alert.no", "No alert");

    /// <summary>The device groups fact.</summary>
    public static readonly TextEntry IndicatorsFactGroups = new("indicators.fact.groups", "Applies to");

    /// <summary>Every device.</summary>
    public static readonly TextEntry IndicatorsAllDevices = new("indicators.all.devices", "All devices");

    /// <summary>The application fact.</summary>
    public static readonly TextEntry IndicatorsFactApplication = new("indicators.fact.application", "Application");

    /// <summary>The description fact.</summary>
    public static readonly TextEntry IndicatorsFactDescription = new("indicators.fact.description", "Description");

    /// <summary>The recommended actions fact.</summary>
    public static readonly TextEntry IndicatorsFactRecommended = new("indicators.fact.recommended", "Recommended");

    /// <summary>The created fact.</summary>
    public static readonly TextEntry IndicatorsFactCreated = new("indicators.fact.created", "Created");

    /// <summary>The updated fact.</summary>
    public static readonly TextEntry IndicatorsFactUpdated = new("indicators.fact.updated", "Last changed");

    /// <summary>The id fact.</summary>
    public static readonly TextEntry IndicatorsFactId = new("indicators.fact.id", "Indicator ID");

    /// <summary>The copy button.</summary>
    public static readonly TextEntry IndicatorsCopyValue = new("indicators.copy.value", "Copy value");

    /// <summary>The toast after copying.</summary>
    public static readonly TextEntry IndicatorsValueCopied = new("indicators.value.copied", "Indicator value copied.");

    /// <summary>Block.</summary>
    public static readonly TextEntry IndicatorsActionBlock = new("indicators.action.block", "Block");

    /// <summary>Block and remediate.</summary>
    public static readonly TextEntry IndicatorsActionRemediate = new("indicators.action.remediate", "Block and remediate");

    /// <summary>The legacy alert and block.</summary>
    public static readonly TextEntry IndicatorsActionAlertBlock = new("indicators.action.alert.block", "Alert and block (legacy)");

    /// <summary>The legacy alert.</summary>
    public static readonly TextEntry IndicatorsActionAlert = new("indicators.action.alert", "Alert (legacy)");

    /// <summary>Allow.</summary>
    public static readonly TextEntry IndicatorsActionAllow = new("indicators.action.allow", "Allow");

    /// <summary>Audit.</summary>
    public static readonly TextEntry IndicatorsActionAudit = new("indicators.action.audit", "Audit");

    /// <summary>Warn.</summary>
    public static readonly TextEntry IndicatorsActionWarn = new("indicators.action.warn", "Warn");
}
