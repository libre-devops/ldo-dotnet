namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// What an address must be before a step may offer it to be opened: absolute, https, and with no
/// user name or password in it. A step builds its links from values it checked; this is the last
/// check, so that nothing else ever reaches the browser.
/// </summary>
public static class StepLinks
{
    /// <summary>Whether an address may be a step's link.</summary>
    /// <param name="address">The address.</param>
    /// <returns>True when it is an absolute https address with no user name or password in it.</returns>
    public static bool IsSafe(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return address.IsAbsoluteUri && address.Scheme == Uri.UriSchemeHttps && address.UserInfo.Length == 0;
    }

    /// <summary>The address, once it is one a step may offer.</summary>
    /// <param name="address">The address, or null for none.</param>
    /// <param name="name">The name of the parameter it came in, for the error.</param>
    /// <returns>The address, or null.</returns>
    /// <exception cref="ArgumentException">It is not an absolute https address, or it holds a user name or password.</exception>
    public static Uri? Checked(Uri? address, string name) =>
        address is null || IsSafe(address) ? address : throw new ArgumentException("A step's link is an absolute https address with no user name or password in it.", name);
}
