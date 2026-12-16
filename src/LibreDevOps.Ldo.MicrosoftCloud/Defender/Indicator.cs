using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>A custom indicator of compromise in Defender for Endpoint: a file hash, address, domain, URL or certificate, and what to do on seeing it.</summary>
/// <param name="Id">Its id.</param>
/// <param name="Value">The hash, address, domain, URL or thumbprint.</param>
/// <param name="Type">FileSha1, FileSha256, FileMd5, CertificateThumbprint, IpAddress, DomainName or Url.</param>
/// <param name="Action">Warn, Block, Audit, Alert, AlertAndBlock, BlockAndRemediate or Allowed.</param>
/// <param name="Severity">Informational, Low, Medium or High.</param>
/// <param name="Title">Its title.</param>
/// <param name="Description">Its description.</param>
/// <param name="RecommendedActions">What it recommends doing.</param>
/// <param name="Application">The application it is for, or empty.</param>
/// <param name="GenerateAlert">Whether seeing it raises an alert.</param>
/// <param name="DeviceGroups">The device groups it applies to; none means every device.</param>
/// <param name="CreatedBy">Who made it.</param>
/// <param name="Created">When it was made.</param>
/// <param name="LastUpdatedBy">Who last changed it.</param>
/// <param name="LastUpdated">When it was last changed.</param>
/// <param name="Expires">When it expires, or null for never.</param>
public sealed record Indicator(
    string Id,
    string Value,
    string Type,
    string Action,
    string Severity,
    string Title,
    string Description,
    string RecommendedActions,
    string Application,
    bool GenerateAlert,
    IReadOnlyList<string> DeviceGroups,
    string CreatedBy,
    DateTimeOffset? Created,
    string LastUpdatedBy,
    DateTimeOffset? LastUpdated,
    DateTimeOffset? Expires)
{
    /// <summary>An indicator as Defender for Endpoint sends it.</summary>
    /// <param name="item">The indicator's JSON.</param>
    /// <returns>The indicator.</returns>
    public static Indicator Read(JsonElement item) =>
        new(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "indicatorValue"),
            JsonFields.Text(item, "indicatorType"),
            JsonFields.Text(item, "action"),
            JsonFields.Text(item, "severity"),
            JsonFields.Text(item, "title"),
            JsonFields.Text(item, "description"),
            JsonFields.Text(item, "recommendedActions"),
            JsonFields.Text(item, "application"),
            JsonFields.Flag(item, "generateAlert") ?? false,
            [.. JsonFields.Items(item, "rbacGroupNames").Where(name => name.ValueKind == JsonValueKind.String).Select(name => name.GetString() ?? string.Empty).Where(name => name.Length > 0)],
            First(JsonFields.Text(item, "createdByDisplayName"), JsonFields.Text(item, "createdBySource"), JsonFields.Text(item, "createdBy")),
            JsonFields.When(item, "creationTimeDateTimeUtc"),
            JsonFields.Text(item, "lastUpdatedBy"),
            JsonFields.When(item, "lastUpdateTime"),
            JsonFields.When(item, "expirationTime"));

    /// <summary>Whether it has expired.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>Whether it has.</returns>
    public bool HasExpired(DateTimeOffset now) => Expires is { } at && at <= now;

    // Who made it, by the most readable name Defender gave.
    private static string First(params string[] names) => names.FirstOrDefault(name => name.Length > 0) ?? string.Empty;
}
