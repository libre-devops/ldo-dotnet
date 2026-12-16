using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

/// <summary>Which of a workspace's three names a person gave.</summary>
public enum WorkspaceNaming
{
    /// <summary>Its Workspace ID: the GUID on its Overview page, which the query API wants.</summary>
    WorkspaceId,

    /// <summary>Its resource id, which Resource Manager wants.</summary>
    ResourceId,

    /// <summary>Its name.</summary>
    Name,
}

/// <summary>
/// A Log Analytics (or Sentinel) workspace as a person named it. A workspace has three names, easy
/// to mix up: its Workspace ID, a GUID, which the query API wants; its resource id; and its name.
/// Any of them is taken, so a person can give whichever they have to hand, and the other two are
/// looked up in Resource Manager when the query API needs the Workspace ID.
/// </summary>
/// <param name="Kind">Which name it is.</param>
/// <param name="Value">The name, as given less white space; a Workspace ID in lower case.</param>
public sealed partial record WorkspaceRef(WorkspaceNaming Kind, string Value)
{
    /// <summary>Reads a workspace's name, whichever of the three it is.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The workspace as named.</returns>
    /// <exception cref="InputException">It is none of them.</exception>
    public static WorkspaceRef Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string value = text.Trim();
        if (Guid.TryParseExact(value, "D", out Guid id))
        {
            return new WorkspaceRef(WorkspaceNaming.WorkspaceId, id.ToString("D"));
        }

        if (value.StartsWith('/'))
        {
            // Checked in full, since it goes into Resource Manager's path as it is.
            return ResourceIdShape().IsMatch(value)
                ? new WorkspaceRef(WorkspaceNaming.ResourceId, value)
                : throw new InputException(CloudTexts.WorkspaceOtherResource.With(new TextValue("text", value)), CloudTexts.WorkspaceHint.With());
        }

        return NameShape().IsMatch(value)
            ? new WorkspaceRef(WorkspaceNaming.Name, value)
            : throw new InputException(CloudTexts.WorkspaceUnknown.With(new TextValue("text", value)), CloudTexts.WorkspaceHint.With());
    }

    /// <inheritdoc />
    public override string ToString() => Value;

    // A workspace's name: 4 to 63 letters, digits and hyphens, not starting or ending with a hyphen.
    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9-]{2,61}[A-Za-z0-9]\\z")]
    private static partial Regex NameShape();

    // A resource group's name is letters, digits, underscores, hyphens, full stops and brackets.
    [GeneratedRegex("^/subscriptions/[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}/resourceGroups/[\\w().-]{1,90}/providers/Microsoft\\.OperationalInsights/workspaces/[A-Za-z0-9][A-Za-z0-9-]{2,61}[A-Za-z0-9]\\z", RegexOptions.IgnoreCase)]
    private static partial Regex ResourceIdShape();
}
