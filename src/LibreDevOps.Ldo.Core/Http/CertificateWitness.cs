using System.Collections.Concurrent;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>
/// Watches certificates being checked and notes the issuer of any that is not trusted. It decides
/// nothing: what it gives back is exactly what .NET decides with no one watching, so a certificate
/// is trusted when it would be and refused when it would be.
/// </summary>
public sealed class CertificateWitness : ICertificateWitness
{
    private readonly ConcurrentDictionary<string, string> refused = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Notes a refused certificate's issuer, and gives .NET's own answer.</summary>
    /// <param name="host">The host asked for, or null when it is not known.</param>
    /// <param name="certificate">The certificate presented.</param>
    /// <param name="errors">What .NET found wrong with it.</param>
    /// <returns>Whether .NET trusts it: true only when it found nothing wrong.</returns>
    public bool Check(string? host, X509Certificate? certificate, SslPolicyErrors errors)
    {
        bool trusted = errors == SslPolicyErrors.None;
        if (!trusted && certificate is not null && !string.IsNullOrEmpty(host))
        {
            refused[host] = Issuer(certificate);
        }

        return trusted;
    }

    /// <inheritdoc />
    public string? IssuerRefused(string host) => refused.TryGetValue(host, out string? issuer) ? issuer : null;

    // The issuer's common name reads best (Contoso Inspection CA); its whole name when it has none.
    private static string Issuer(X509Certificate certificate)
    {
        string named = certificate is X509Certificate2 full ? full.GetNameInfo(X509NameType.SimpleName, forIssuer: true) : string.Empty;
        return named.Length > 0 ? named : certificate.Issuer;
    }
}
