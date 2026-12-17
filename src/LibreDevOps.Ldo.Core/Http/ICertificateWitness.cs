namespace LibreDevOps.Ldo.Core.Http;

/// <summary>Remembers who issued a certificate that was not trusted, to name a proxy that inspects TLS.</summary>
public interface ICertificateWitness
{
    /// <summary>Gives the issuer of the last certificate a host presented that was not trusted.</summary>
    /// <param name="host">The host asked for.</param>
    /// <returns>The issuer's name, or null when none was refused.</returns>
    string? IssuerRefused(string host);
}
