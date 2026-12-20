using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Apis;

[TestClass]
public sealed class HttpApisTests : IDisposable
{
    private static readonly HttpApi Cmdb = new("cmdb", "CMDB", new Uri("https://cmdb.contoso.example/api/"), ApiAuth.Basic, "svc-ldo");
    private static readonly HttpApi Tickets = new("tickets", "Tickets", new Uri("https://tickets.contoso.example/v2/"), ApiAuth.Bearer, null);
    private static readonly HttpApi Status = new("status", "Status", new Uri("https://status.contoso.example/"), ApiAuth.None, null);

    private readonly FakeTransport network = new();
    private readonly CountingStore secrets = new();
    private readonly HttpApis apis;

    public HttpApisTests() => apis = new HttpApis([Cmdb, Tickets, Status], network, secrets, new FakeTimeProvider(), "ldo-dotnet/0.7.0");

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void Making_them_reads_nothing_from_the_store()
    {
        _ = apis.ClientFor(Cmdb);

        Assert.AreEqual(0, secrets.Reads);
    }

    [TestMethod]
    public void An_api_is_found_by_its_id_as_written()
    {
        Assert.AreSame(Tickets, apis.Find("tickets"));
        Assert.IsNull(apis.Find("Tickets"));
        Assert.AreSame(apis.ClientFor(Cmdb), apis.ClientFor(Cmdb));
    }

    [TestMethod]
    public void A_password_kept_is_trimmed_set_and_forgotten_under_the_apis_own_name()
    {
        apis.Keep(Cmdb, "  pa55-Word!demo \r\n".Trim('\r', '\n'));

        Assert.AreEqual("pa55-Word!demo", secrets.Read("ldo-dotnet/api/cmdb"));
        Assert.AreEqual("svc-ldo", secrets.Account);
        Assert.IsTrue(apis.IsSet(Cmdb));
        Assert.IsFalse(apis.IsSet(Tickets));

        apis.Forget(Cmdb);

        Assert.IsFalse(apis.IsSet(Cmdb));
    }

    [TestMethod]
    public void A_token_is_kept_against_the_apis_id()
    {
        apis.Keep(Tickets, "tok-0000-demo");

        Assert.AreEqual(("tickets", true), (secrets.Account, apis.IsSet(Tickets)));
    }

    [TestMethod]
    public void Nothing_is_kept_for_an_api_with_no_sign_in_or_text_that_is_not_one_line()
    {
        Assert.ThrowsExactly<ArgumentException>(() => apis.Keep(Status, "anything"));
        Assert.ThrowsExactly<ArgumentException>(() => apis.Keep(Cmdb, " "));
        Assert.ThrowsExactly<ArgumentException>(() => apis.Keep(Cmdb, "two\nlines"));
        Assert.IsFalse(apis.IsSet(Status));
        Assert.AreEqual(0, secrets.Writes);
    }

    [TestMethod]
    public void A_store_that_can_not_be_read_counts_as_not_set()
    {
        secrets.FailWith = new ConfigException(CoreTexts.Written.With(new TextValue("text", "The store is locked.")));

        Assert.IsFalse(apis.IsSet(Cmdb));
    }

    [TestMethod]
    public void Only_text_on_one_line_can_be_a_secret()
    {
        Assert.IsTrue(HttpApis.IsSecret("pa55 word"));
        Assert.IsFalse(HttpApis.IsSecret(string.Empty));
        Assert.IsFalse(HttpApis.IsSecret("tab\there"));
    }

    // A store that counts what is asked of it, and can fail.
    private sealed class CountingStore : ISecretStore
    {
        private readonly MemorySecretStore kept = new();

        public int Reads { get; private set; }

        public int Writes { get; private set; }

        public string? Account { get; private set; }

        public Exception? FailWith { get; set; }

        public string? Read(string name)
        {
            Reads++;
            return FailWith is null ? kept.Read(name) : throw FailWith;
        }

        public void Write(string name, string account, string secret)
        {
            Writes++;
            Account = account;
            kept.Write(name, account, secret);
        }

        public void Delete(string name) => kept.Delete(name);
    }
}
