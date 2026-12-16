namespace LibreDevOps.Ldo.App.Shell;

/// <summary>Opens a web address in the person's browser.</summary>
public interface ILinkOpener
{
    /// <summary>Opens an HTTPS address; any other is refused.</summary>
    /// <param name="address">The address.</param>
    /// <returns>Whether it was opened.</returns>
    bool Open(Uri address);
}
