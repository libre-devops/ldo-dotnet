using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class CertificateWitnessTests : IDisposable
{
    private readonly ECDsa key = ECDsa.Create();
    private readonly X509Certificate2 certificate;

    public CertificateWitnessTests()
    {
        CertificateRequest request = new("CN=Contoso Inspection CA, O=Contoso", key, HashAlgorithmName.SHA256);
        certificate = request.CreateSelfSigned(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    public void Dispose()
    {
        certificate.Dispose();
        key.Dispose();
    }

    [TestMethod]
    public void A_certificate_with_nothing_wrong_is_trusted_and_nothing_is_noted()
    {
        CertificateWitness witness = new();

        Assert.IsTrue(witness.Check("graph.microsoft.com", certificate, SslPolicyErrors.None));
        Assert.IsNull(witness.IssuerRefused("graph.microsoft.com"));
    }

    [TestMethod]
    [DataRow(SslPolicyErrors.RemoteCertificateChainErrors)]
    [DataRow(SslPolicyErrors.RemoteCertificateNameMismatch)]
    public void A_certificate_with_anything_wrong_is_refused_and_its_issuer_noted_for_the_host(SslPolicyErrors errors)
    {
        CertificateWitness witness = new();

        Assert.IsFalse(witness.Check("graph.microsoft.com", certificate, errors));
        Assert.AreEqual(("Contoso Inspection CA", null), (witness.IssuerRefused("GRAPH.microsoft.com"), witness.IssuerRefused("management.azure.com")));
    }

    [TestMethod]
    public void A_certificate_of_the_older_type_is_named_by_its_whole_issuer()
    {
        using X509Certificate older = new(certificate);
        CertificateWitness witness = new();

        witness.Check("graph.microsoft.com", older, SslPolicyErrors.RemoteCertificateChainErrors);

        Assert.AreEqual("CN=Contoso Inspection CA, O=Contoso", witness.IssuerRefused("graph.microsoft.com"));
    }

    [TestMethod]
    public void Without_a_host_or_a_certificate_a_refusal_notes_nothing_and_is_still_a_refusal()
    {
        CertificateWitness witness = new();

        Assert.IsFalse(witness.Check(null, certificate, SslPolicyErrors.RemoteCertificateChainErrors));
        Assert.IsFalse(witness.Check("graph.microsoft.com", null, SslPolicyErrors.RemoteCertificateNotAvailable));
        Assert.IsNull(witness.IssuerRefused("graph.microsoft.com"));
    }
}
