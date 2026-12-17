using System.Buffers.Text;
using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PrincipalsTests
{
    [TestMethod]
    public async Task Each_area_is_for_the_person_its_own_apis_token_names()
    {
        TokenPrincipals principals = new(new Fixed("""{"oid":"0B0B0B0B-0000-0000-0000-00000000000A","scp":"user_impersonation"}"""), new Fixed("""{"oid":"0b0b0b0b-0000-0000-0000-00000000000b","idtyp":"user"}"""));

        Assert.AreEqual("0b0b0b0b-0000-0000-0000-00000000000a", await principals.ForAsync(PimArea.Azure, CancellationToken.None));
        Assert.AreEqual("0b0b0b0b-0000-0000-0000-00000000000b", await principals.ForAsync(PimArea.Entra, CancellationToken.None));
        Assert.AreEqual("0b0b0b0b-0000-0000-0000-00000000000b", await principals.ForAsync(PimArea.Groups, CancellationToken.None));
    }

    [TestMethod]
    [DataRow("""{"oid":"0b0b0b0b-0000-0000-0000-00000000000a","idtyp":"app"}""", "pim.principal.app")]
    [DataRow("""{"oid":"0b0b0b0b-0000-0000-0000-00000000000a","roles":["Directory.Read.All"]}""", "pim.principal.app")]
    [DataRow("""{"oid":"0b0b0b0b-0000-0000-0000-00000000000a","roles":[],"scp":" "}""", "pim.principal.app")]
    [DataRow("""{"scp":"user_impersonation"}""", "pim.principal.none")]
    [DataRow("""{"oid":"someone"}""", "pim.principal.none")]
    public async Task An_apps_sign_in_or_one_that_names_nobody_is_refused(string payload, string code)
    {
        TokenPrincipals principals = new(new Fixed(payload), new Fixed(payload));

        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => principals.ForAsync(PimArea.Azure, CancellationToken.None));

        Assert.AreEqual(code, error.Code);
        Assert.AreEqual("Use a profile that signs in with your user account.", error.Hint?.ToString());
    }

    [TestMethod]
    public async Task A_person_whose_token_also_has_roles_is_still_a_person()
    {
        TokenPrincipals principals = new(new Fixed("""{"oid":"0b0b0b0b-0000-0000-0000-00000000000a","scp":"x","roles":["r"]}"""), new Fixed("{}"));

        Assert.AreEqual("0b0b0b0b-0000-0000-0000-00000000000a", await principals.ForAsync(PimArea.Azure, CancellationToken.None));
    }

    private sealed class Fixed(string payload) : ITokenSource
    {
        public Task<AccessToken> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new AccessToken("eyJhbGciOiJub25lIn0." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload)) + ".sig", DateTimeOffset.MaxValue));

        public void Drop(AccessToken used)
        {
        }
    }
}
