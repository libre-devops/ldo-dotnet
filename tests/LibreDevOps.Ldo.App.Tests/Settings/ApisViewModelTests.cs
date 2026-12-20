using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ApisViewModelTests : IDisposable
{
    private readonly FakeTransport transport = new();

    public void Dispose() => transport.Dispose();

    // One row for each API in the file's order, each read from the store only when refreshed: one
    // whose password is set, one whose isn't.
    [TestMethod]
    public void Each_api_is_a_row_whose_password_is_looked_for_once_the_app_has_started()
    {
        MemorySecretStore store = new();
        HttpApis apis = new(
            [new HttpApi("cmdb", "CMDB", new Uri("https://cmdb.contoso.example/api/"), ApiAuth.Basic, "svc-ldo"), new HttpApi("itsm", "ITSM", new Uri("https://itsm.contoso.example/"), ApiAuth.Bearer, null)],
            transport,
            store,
            new FakeTimeProvider(),
            "ldo-dotnet/test");
        apis.Keep(apis.All[0], "demo-password-not-real");
        ApisViewModel part = new(apis);

        Assert.AreEqual((true, false, false, string.Empty), (part.HasRows, part.HasNone, part.HasProblem, part.ProblemText));
        Assert.AreEqual("CMDB ITSM", string.Join(' ', part.Rows.Select(row => row.Name)));
        Assert.IsTrue(part.Rows.All(row => row.IsSet is null));

        part.Refresh();

        Assert.AreEqual("Password set|No token set", string.Join('|', part.Rows.Select(row => row.StateText)));
    }

    // With no apis table, it says how to add one; with one that couldn't be used, what was wrong.
    [TestMethod]
    public void No_apis_says_how_to_add_one_and_a_table_that_couldnt_be_used_says_why()
    {
        ApisViewModel none = new(null);
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => ApiSettings.From(SettingsFile.Parse("""{"apis": {"cmdb": {"base_url": "http://cmdb.contoso.example/", "auth": "none"}}}""", "settings.json")));
        ApisViewModel broken = new(null, Problem.From(refused));

        Assert.AreEqual((false, true, false), (none.HasRows, none.HasNone, none.HasProblem));
        Assert.AreEqual((false, false, true), (broken.HasRows, broken.HasNone, broken.HasProblem));
        StringAssert.StartsWith(broken.ProblemText, "Couldn't read the APIs: Settings file: apis.cmdb.base_url must be", StringComparison.Ordinal);
        none.Refresh();
    }
}
