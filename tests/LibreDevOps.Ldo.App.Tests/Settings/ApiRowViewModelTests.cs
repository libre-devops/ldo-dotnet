using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ApiRowViewModelTests : IDisposable
{
    private const string Typed = "s3cret-typed-not-real";

    private static readonly HttpApi Cmdb = new("cmdb", "CMDB", new Uri("https://cmdb.contoso.example/api/"), ApiAuth.Basic, "svc-ldo");
    private static readonly HttpApi Itsm = new("itsm", "ITSM", new Uri("https://itsm.contoso.example/api/"), ApiAuth.Bearer, null);
    private static readonly HttpApi Status = new("status", "Status", new Uri("https://status.contoso.example/"), ApiAuth.None, null);

    private readonly FakeTransport transport = new();
    private readonly CountingStore store = new();
    private readonly HttpApis apis;

    public ApiRowViewModelTests() => apis = new HttpApis([Cmdb, Itsm, Status], transport, store, new FakeTimeProvider(), "ldo-dotnet/test");

    public void Dispose() => transport.Dispose();

    // Made, it reads nothing from the store: only Refresh, once the app has started, asks it.
    [TestMethod]
    public void A_row_says_the_api_and_its_sign_in_and_asks_the_store_only_when_refreshed()
    {
        ApiRowViewModel cmdb = new(Cmdb, apis);
        ApiRowViewModel itsm = new(Itsm, apis);
        ApiRowViewModel status = new(Status, apis);

        Assert.AreEqual(("CMDB", "https://cmdb.contoso.example/api/", "Basic, as svc-ldo"), (cmdb.Name, cmdb.Address, cmdb.AuthText));
        Assert.AreEqual(("Bearer token", "No sign-in"), (itsm.AuthText, status.AuthText));
        Assert.AreEqual((null, string.Empty, false, 0), (cmdb.IsSet, cmdb.StateText, cmdb.HasState, store.Reads));

        cmdb.Refresh();
        itsm.Refresh();
        status.Refresh();

        Assert.AreEqual((false, "No password set", true), (cmdb.IsSet, cmdb.StateText, cmdb.HasState));
        Assert.AreEqual("No token set", itsm.StateText);
        Assert.AreEqual((null, string.Empty, false, false), (status.IsSet, status.StateText, status.TakesSecret, status.IsShowing));
        Assert.AreEqual(2, store.Reads, "An API with no sign-in has nothing to look for.");
    }

    // Set password... opens the form; Save keeps what was typed, and the row says it is set; Remove
    // forgets it. What was typed is never in anything the row shows.
    [TestMethod]
    public void A_password_is_saved_from_the_form_and_removed_and_never_shown()
    {
        ApiRowViewModel row = new(Cmdb, apis);
        row.Refresh();
        Assert.IsFalse(row.RemoveCommand.CanExecute(null));
        Assert.AreEqual(("Set password...", "Remove password", "Password"), (row.SetText, row.RemoveText, row.SecretLabel));
        Assert.AreEqual(("Set password: CMDB", "Remove password: CMDB"), (row.SetSpoken, row.RemoveSpoken));
        Assert.AreEqual(("Save password: CMDB", "Cancel: CMDB", "CMDB"), (row.SaveSpoken, row.CancelSpoken, row.ToString()));

        row.SetCommand.Execute(null);
        Assert.AreEqual((true, false), (row.IsEditing, row.IsShowing));

        row.SaveCommand.Execute($"  {Typed}  ");

        Assert.AreEqual((false, true, "Password set", string.Empty), (row.IsEditing, row.IsSet, row.StateText, row.ProblemText));
        Assert.AreEqual(Typed, store.Read(Cmdb.SecretName), "Its spaces at either end are left out.");
        Assert.AreEqual("svc-ldo", store.Account);
        Assert.IsTrue(row.RemoveCommand.CanExecute(null));
        Assert.IsFalse(Shown(row).Any(text => text.Contains(Typed, StringComparison.Ordinal)));

        row.RemoveCommand.Execute(null);

        Assert.AreEqual((false, "No password set"), (row.IsSet, row.StateText));
        Assert.IsNull(store.Read(Cmdb.SecretName));
    }

    // Nothing typed, or more than one line, is not kept, and the form stays open to try again; Cancel
    // closes it, keeping nothing.
    [TestMethod]
    [DataRow("", "Enter the password.", DisplayName = "nothing")]
    [DataRow("   ", "Enter the password.", DisplayName = "spaces")]
    [DataRow("line one\nline two", "Couldn't save the password: enter it on one line.", DisplayName = "two lines")]
    public void A_password_that_cant_be_kept_as_typed_says_why_and_the_form_stays_open(string typed, string said)
    {
        ApiRowViewModel row = new(Cmdb, apis);
        row.SetCommand.Execute(null);

        row.SaveCommand.Execute(typed);

        Assert.AreEqual((said, true, 0), (row.ProblemText, row.IsEditing, store.Writes));

        row.CancelCommand.Execute(null);
        Assert.AreEqual((string.Empty, false, false), (row.ProblemText, row.IsEditing, row.HasProblem));
    }

    [TestMethod]
    public void A_token_has_its_own_words()
    {
        ApiRowViewModel row = new(Itsm, apis);
        row.SetCommand.Execute(null);
        row.SaveCommand.Execute(null);

        Assert.AreEqual("Enter the token.", row.ProblemText);
        row.SaveCommand.Execute("a\tb\nc");
        Assert.AreEqual("Couldn't save the token: enter it on one line.", row.ProblemText);

        row.SaveCommand.Execute(Typed);
        Assert.AreEqual(("Token set", "Set token...", "Remove token", "Token", "Set token: ITSM", "Remove token: ITSM"), (row.StateText, row.SetText, row.RemoveText, row.SecretLabel, row.SetSpoken, row.RemoveSpoken));
        Assert.AreEqual(("Save token: ITSM", "Cancel: ITSM"), (row.SaveSpoken, row.CancelSpoken));
    }

    // Credential Manager can refuse: that is said, with what it said, and what was typed is not.
    [TestMethod]
    public void A_store_that_cant_be_used_is_said_without_what_was_typed()
    {
        ApiRowViewModel row = new(Cmdb, apis);
        store.FailWith = new ConfigException(CoreTexts.SecretsFailed.With(new TextValue("problem", "Element not found.")));
        row.SetCommand.Execute(null);

        row.SaveCommand.Execute(Typed);

        Assert.AreEqual("Couldn't use Windows Credential Manager: Couldn't access Windows Credential Manager: Element not found.", row.ProblemText);
        Assert.AreEqual((true, null), (row.IsEditing, row.IsSet));
        Assert.DoesNotContain(Typed, row.ProblemText);

        store.FailWith = null;
        row.SaveCommand.Execute(Typed);
        store.FailWith = new ConfigException(CoreTexts.SecretsFailed.With(new TextValue("problem", "Access is denied.")));
        row.RemoveCommand.Execute(null);

        Assert.AreEqual((true, "Couldn't use Windows Credential Manager: Couldn't access Windows Credential Manager: Access is denied."), (row.IsSet, row.ProblemText));
    }

    // Everything the row says, for a check that what was typed is in none of it.
    private static IEnumerable<string> Shown(ApiRowViewModel row) =>
        [row.Name, row.Address, row.AuthText, row.StateText, row.ProblemText, row.SetText, row.SetSpoken, row.RemoveText, row.RemoveSpoken, row.SecretLabel, row.SaveSpoken, row.CancelSpoken, row.ToString() ?? string.Empty];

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
            return kept.Read(name);
        }

        public void Write(string name, string account, string secret)
        {
            if (FailWith is not null)
            {
                throw FailWith;
            }

            Writes++;
            Account = account;
            kept.Write(name, account, secret);
        }

        public void Delete(string name)
        {
            if (FailWith is not null)
            {
                throw FailWith;
            }

            kept.Delete(name);
        }
    }
}
