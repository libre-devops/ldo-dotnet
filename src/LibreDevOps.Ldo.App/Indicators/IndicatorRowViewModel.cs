using System.Globalization;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Indicators;

/// <summary>One custom indicator on the Indicators page, and the rest of it for when it is chosen.</summary>
public sealed class IndicatorRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    /// <summary>How soon an expiry is flagged.</summary>
    public static readonly TimeSpan Soon = TimeSpan.FromDays(7);

    private const string Dash = "-";
    private readonly string searched;

    /// <summary>Makes the row.</summary>
    /// <param name="indicator">The indicator.</param>
    /// <param name="now">The time now, for its expiry.</param>
    /// <param name="zone">The time zone its times are shown in.</param>
    public IndicatorRowViewModel(Indicator indicator, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(indicator);
        Id = indicator.Id;
        Value = indicator.Value;
        Kind = IndicatorWords.Kind(indicator.Type);
        TypeText = IndicatorWords.Type(indicator.Type);
        ActionText = IndicatorWords.Action(indicator.Action);
        ActionKey = IndicatorWords.ActionKey(indicator.Action);
        Title = indicator.Title.Length > 0 ? indicator.Title : Dash;
        Caption = string.Join(" · ", new[] { indicator.Severity, indicator.CreatedBy }.Where(part => part.Length > 0));
        IsExpired = indicator.HasExpired(now);
        ExpiresSoon = !IsExpired && indicator.Expires is { } at && at - now <= Soon;
        ExpiryKey = IsExpired ? "EXPIRED" : ExpiresSoon ? "SOON" : string.Empty;
        ExpiresText = Expiry(indicator.Expires, now);
        Facts =
        [
            new(AppTexts.IndicatorsType.Format(), TypeText),
            new(AppTexts.IndicatorsAction.Format(), ActionText),
            new(AppTexts.IndicatorsFactSeverity.Format(), Or(indicator.Severity)),
            new(AppTexts.IndicatorsFactAlert.Format(), (indicator.GenerateAlert ? AppTexts.IndicatorsAlertYes : AppTexts.IndicatorsAlertNo).Format()),
            new(AppTexts.IndicatorsFactGroups.Format(), indicator.DeviceGroups.Count > 0 ? string.Join(", ", indicator.DeviceGroups) : AppTexts.IndicatorsAllDevices.Format()),
            new(AppTexts.IndicatorsFactApplication.Format(), Or(indicator.Application)),
            new(AppTexts.IndicatorsFactDescription.Format(), Or(indicator.Description)),
            new(AppTexts.IndicatorsFactRecommended.Format(), Or(indicator.RecommendedActions)),
            new(AppTexts.IndicatorsFactCreated.Format(), By(indicator.Created, indicator.CreatedBy, zone)),
            new(AppTexts.IndicatorsFactUpdated.Format(), By(indicator.LastUpdated, indicator.LastUpdatedBy, zone)),
            new(AppTexts.IndicatorsExpires.Format(), indicator.Expires is { } expires ? When(expires, zone) : AppTexts.IndicatorsNever.Format()),
            new(AppTexts.IndicatorsFactId.Format(), indicator.Id),
        ];
        searched = string.Join(' ', indicator.Value, indicator.Title, indicator.Description, indicator.CreatedBy, TypeText, ActionText, indicator.Application);
    }

    /// <summary>Its id.</summary>
    public string Id { get; }

    /// <summary>The hash, address, domain, URL or thumbprint.</summary>
    public string Value { get; }

    /// <summary>Which chip it falls under: 1 files, 2 addresses, 3 domains, 4 URLs, 5 certificates, 0 anything else.</summary>
    public int Kind { get; }

    /// <summary>Its type in words: SHA-256, IP address, Domain and so on.</summary>
    public string TypeText { get; }

    /// <summary>What Defender does on seeing it, in words.</summary>
    public string ActionText { get; }

    /// <summary>What it does, for the view's colours: BLOCK, ALLOW or WATCH.</summary>
    public string ActionKey { get; }

    /// <summary>Its title.</summary>
    public string Title { get; }

    /// <summary>Its severity and who made it.</summary>
    public string Caption { get; }

    /// <summary>Whether it has expired.</summary>
    public bool IsExpired { get; }

    /// <summary>Whether it expires within a week.</summary>
    public bool ExpiresSoon { get; }

    /// <summary>EXPIRED, SOON or empty, for the view's colours.</summary>
    public string ExpiryKey { get; }

    /// <summary>When it expires, in words.</summary>
    public string ExpiresText { get; }

    /// <summary>The rest of it, for when it is chosen.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Whether a word typed is in its value, title, description, maker, type or action.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is.</returns>
    public bool Holds(string word) => searched.Contains(word, StringComparison.OrdinalIgnoreCase);

    // Never, how long ago it expired, or how long it has left.
    private static string Expiry(DateTimeOffset? expires, DateTimeOffset now)
    {
        if (expires is not { } at)
        {
            return AppTexts.IndicatorsNever.Format();
        }

        TimeSpan left = at - now;
        if (left <= TimeSpan.Zero)
        {
            return AppTexts.IndicatorsExpired.Format(new TextValue("ago", Approvals.ApprovalRowViewModel.Ago(at, now)));
        }

        return left < TimeSpan.FromDays(1)
            ? AppTexts.IndicatorsLeftHours.Format(new TextValue("hours", Math.Max(1, (int)Math.Ceiling(left.TotalHours))))
            : AppTexts.IndicatorsLeftDays.Format(new TextValue("days", (int)Math.Ceiling(left.TotalDays)));
    }

    private static string By(DateTimeOffset? time, string who, TimeZoneInfo zone) =>
        string.Join(AppTexts.IndicatorsBy.Format(), new[] { time is { } at ? When(at, zone) : string.Empty, who }.Where(part => part.Length > 0)) is { Length: > 0 } said ? said : Dash;

    private static string When(DateTimeOffset time, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(time, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static string Or(string value) => value.Length > 0 ? value : Dash;
}

/// <summary>An indicator's values as Defender sends them, in words.</summary>
internal static class IndicatorWords
{
    public static int Kind(string type) => type.ToUpperInvariant() switch
    {
        "FILESHA1" or "FILESHA256" or "FILEMD5" => 1,
        "IPADDRESS" => 2,
        "DOMAINNAME" => 3,
        "URL" => 4,
        "CERTIFICATETHUMBPRINT" => 5,
        _ => 0,
    };

    public static string Type(string type) => type.ToUpperInvariant() switch
    {
        "FILESHA1" => "SHA-1",
        "FILESHA256" => "SHA-256",
        "FILEMD5" => "MD5",
        "IPADDRESS" => AppTexts.IndicatorsTypeAddress.Format(),
        "DOMAINNAME" => AppTexts.IndicatorsTypeDomain.Format(),
        "URL" => "URL",
        "CERTIFICATETHUMBPRINT" => AppTexts.IndicatorsTypeCertificate.Format(),
        _ => type,
    };

    public static string Action(string action) => action.ToUpperInvariant() switch
    {
        "BLOCK" => AppTexts.IndicatorsActionBlock.Format(),
        "BLOCKANDREMEDIATE" => AppTexts.IndicatorsActionRemediate.Format(),
        "ALERTANDBLOCK" => AppTexts.IndicatorsActionAlertBlock.Format(),
        "ALERT" => AppTexts.IndicatorsActionAlert.Format(),
        "ALLOWED" => AppTexts.IndicatorsActionAllow.Format(),
        "AUDIT" => AppTexts.IndicatorsActionAudit.Format(),
        "WARN" => AppTexts.IndicatorsActionWarn.Format(),
        _ => action,
    };

    public static string ActionKey(string action) => action.ToUpperInvariant() switch
    {
        "BLOCK" or "BLOCKANDREMEDIATE" or "ALERTANDBLOCK" => "BLOCK",
        "ALLOWED" => "ALLOW",
        _ => "WATCH",
    };
}
