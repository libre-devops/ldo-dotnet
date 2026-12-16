using System.ComponentModel;
using System.Diagnostics;
using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.Desktop.Files;

/// <summary>Opens an HTTPS address in the person's default browser, and nothing else.</summary>
public sealed class LinkOpener : ILinkOpener
{
    /// <inheritdoc />
    public bool Open(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (!address.IsAbsoluteUri || address.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        try
        {
            using Process? browser = Process.Start(new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true });
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
