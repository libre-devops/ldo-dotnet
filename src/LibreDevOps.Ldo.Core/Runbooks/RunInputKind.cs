namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>What kind of thing a runbook asks for when it is run, which says how it is checked.</summary>
public enum RunInputKind
{
    /// <summary>A device's name, such as web01 or lt-con-0142.contoso.example.</summary>
    Device,

    /// <summary>A user's sign-in name, such as a.fraser@contoso.example, or an account name.</summary>
    User,

    /// <summary>An IP address, IPv4 or IPv6.</summary>
    Ip,

    /// <summary>An incident's number.</summary>
    Incident,

    /// <summary>A file's hash: MD5, SHA-1 or SHA-256, in hex.</summary>
    Hash,

    /// <summary>A line of text, up to 256 letters.</summary>
    Text,

    /// <summary>
    /// A note in the person's own words, such as a handover: several lines, up to 4,000 characters.
    /// It goes only where their own words go (a Jira comment or description, and the run report),
    /// never into a hunt, a query, an issue's summary or a path.
    /// </summary>
    Note,
}
