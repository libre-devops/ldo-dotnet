namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// A role's identity, from the service's own ids, made so that two spellings of one role are equal.
/// It is compared and logged, never sent.
/// </summary>
public readonly record struct RoleKey
{
    private RoleKey(PimArea area, string roleId, string place)
    {
        Area = area;
        RoleId = roleId;
        Place = place;
    }

    /// <summary>Where the role is held.</summary>
    public PimArea Area { get; }

    /// <summary>
    /// The role: an Azure role definition's GUID, an Entra role definition's id, or a group's access
    /// (member or owner), lower-cased but for a group's access, which Graph compares exactly.
    /// </summary>
    public string RoleId { get; }

    /// <summary>Where it applies: an Azure scope, an Entra directory scope, a group's id. Lower-cased.</summary>
    public string Place { get; }

    /// <summary>Makes a key from the ids a service gave.</summary>
    /// <param name="area">Where the role is held.</param>
    /// <param name="roleId">The role's id as the service spelt it. For Azure, the whole role definition id: only its last part counts, as one role is spelt under whichever scope it was read at.</param>
    /// <param name="place">Where it applies, as the service spelt it. An empty Entra scope is the whole directory.</param>
    /// <returns>The key.</returns>
    public static RoleKey Of(PimArea area, string roleId, string place)
    {
        ArgumentNullException.ThrowIfNull(roleId);
        ArgumentNullException.ThrowIfNull(place);
        string role = roleId.Trim();
        string where = place.Trim();
        if (area == PimArea.Azure)
        {
            role = role.TrimEnd('/');
            role = role[(role.LastIndexOf('/') + 1)..];
        }

        if (area == PimArea.Entra && where.Length == 0)
        {
            where = "/";
        }

#pragma warning disable CA1308 // A key is compared, never shown; Microsoft writes ids in lower case.
        return new RoleKey(area, area == PimArea.Groups ? role : role.ToLowerInvariant(), where.ToLowerInvariant());
#pragma warning restore CA1308
    }

    /// <summary>Gives the key as one piece of text, such as azure|ffffffff-...|/subscriptions/....</summary>
    /// <returns>The text.</returns>
#pragma warning disable CA1308 // The area's name in a key is lower case, as the other ldo tools write it.
    public override string ToString() => $"{Area.ToString().ToLowerInvariant()}|{RoleId}|{Place}";
#pragma warning restore CA1308
}
