using LibreDevOps.Ldo.App.Expiry;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

namespace LibreDevOps.Ldo.App.Tests.Expiry;

[TestClass]
public sealed class ExpiryRowViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);
    private static readonly TimeSpan Month = TimeSpan.FromDays(30);
    private static readonly string[] Typed = ["expenses", "PRODUCTION", "secret", "registration", "a1a1a1a1"];

    [TestMethod]
    [DataRow(-1.0, "ENDED", "Expired", true)]
    [DataRow(0.5, "ENDING", "Expiring", true)]
    [DataRow(30.0, "ENDING", "Expiring", true)]
    [DataRow(31.0, "FINE", "Valid", false)]
    public void A_credential_stands_against_the_window_by_when_it_ends(double days, string key, string text, bool attention)
    {
        ExpiryRowViewModel row = new(Credential(Now.AddDays(days)), Now, TimeZoneInfo.Utc);

        row.Judge(Now, Month);

        Assert.AreEqual((key, text, attention), (row.StateKey, row.StateText, row.NeedsAttention));
    }

    [TestMethod]
    public void A_credential_with_no_end_never_needs_attention_and_says_so()
    {
        ExpiryRowViewModel row = new(Credential(null), Now, TimeZoneInfo.Utc);

        row.Judge(Now, Month);

        Assert.AreEqual(("NOEND", "No expiry", false, "never", "never"), (row.StateKey, row.StateText, row.NeedsAttention, row.LeftText, row.EndsText));
    }

    [TestMethod]
    public void A_vault_item_turned_off_is_disabled_whenever_it_ends_since_nothing_can_use_it()
    {
        ExpiryRowViewModel row = new(Item(Now.AddDays(-40), enabled: false), Now, TimeZoneInfo.Utc);

        row.Judge(Now, Month);

        Assert.AreEqual(("DISABLED", "Disabled", false, "40 days ago"), (row.StateKey, row.StateText, row.NeedsAttention, row.LeftText));
        Assert.AreEqual("Enabled No", Fact(row, "Enabled"));
    }

    [TestMethod]
    [DataRow(9.0, "in 9 days")]
    [DataRow(1.5, "in 1 day")]
    [DataRow(0.2, "today")]
    [DataRow(-0.2, "1 day ago")]
    public void How_long_is_left_is_said_in_whole_days(double days, string left) =>
        Assert.AreEqual(left, new ExpiryRowViewModel(Credential(Now.AddDays(days)), Now, TimeZoneInfo.Utc).LeftText);

    [TestMethod]
    public void An_apps_secret_reads_with_its_app_and_is_copied_by_the_apps_id()
    {
        ExpiryRowViewModel row = new(Credential(Now.AddDays(9)), Now, TimeZoneInfo.Utc);

        Assert.AreEqual(("Production", "Secret · Contoso Expenses · App registration", "2026-12-25 09:30"), (row.NameText, row.CaptionText, row.EndsText));
        Assert.AreEqual("a1a1a1a1-0000-0000-0000-000000000001", row.CopyValue);
        Assert.AreEqual(
            "Source App registration|Resource Contoso Expenses|Type Secret|Name Production|Expires 2026-12-25 09:30|Time left in 9 days|Start date 2025-12-16 09:30|Application (client) ID a1a1a1a1-0000-0000-0000-000000000001|Object ID c0000000-0000-0000-0000-000000000001|Key ID e0000000-0000-0000-0000-000000000001",
            string.Join('|', row.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    [TestMethod]
    public void A_secret_with_no_description_is_named_by_its_first_characters_and_one_with_neither_by_a_dash()
    {
        AppCredential hinted = Credential(Now.AddDays(9)) with { Name = string.Empty };

        Assert.AreEqual("starts with Kx9", new ExpiryRowViewModel(hinted, Now, TimeZoneInfo.Utc).NameText);
        Assert.AreEqual("-", new ExpiryRowViewModel(hinted with { Hint = string.Empty }, Now, TimeZoneInfo.Utc).NameText);
    }

    [TestMethod]
    public void An_enterprise_apps_certificate_says_where_it_is_and_an_app_with_no_name_is_its_app_id()
    {
        AppCredential saml = Credential(Now.AddDays(18)) with { Owner = CredentialOwner.ServicePrincipal, OwnerName = string.Empty, Kind = AppCredentialKind.Certificate };

        Assert.AreEqual("Certificate · a1a1a1a1-0000-0000-0000-000000000001 · Enterprise app", new ExpiryRowViewModel(saml, Now, TimeZoneInfo.Utc).CaptionText);
    }

    [TestMethod]
    public void A_vault_item_reads_with_its_vault_and_is_copied_by_its_identifier()
    {
        ExpiryRowViewModel row = new(Item(Now.AddDays(-3)), Now, TimeZoneInfo.Utc);

        Assert.AreEqual(("legacy-api-key", "Secret · kv-contoso-app · Key Vault", "https://kv-contoso-app.vault.azure.net/secrets/legacy-api-key"), (row.NameText, row.CaptionText, row.CopyValue));
        Assert.AreEqual(
            "Source Key Vault|Resource kv-contoso-app|Type Secret|Name legacy-api-key|Expires 2026-12-13 09:30|Time left 3 days ago|Start date 2026-01-01 00:00|Updated 2026-06-01 00:00|Enabled Yes|Content type text/plain|Identifier https://kv-contoso-app.vault.azure.net/secrets/legacy-api-key",
            string.Join('|', row.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    [TestMethod]
    [DataRow(VaultItemKind.Certificate, "Certificate")]
    [DataRow(VaultItemKind.Key, "Key")]
    public void Each_kind_in_a_vault_has_its_word(VaultItemKind kind, string word) =>
        Assert.AreEqual(word, new ExpiryRowViewModel(Item(null) with { Kind = kind, Enabled = null }, Now, TimeZoneInfo.Utc).KindText);

    [TestMethod]
    public void Words_typed_are_found_in_what_holds_it_its_name_kind_and_where()
    {
        ExpiryRowViewModel row = new(Credential(Now.AddDays(9)), Now, TimeZoneInfo.Utc);

        Assert.IsTrue(Typed.All(row.Holds));
        Assert.IsFalse(row.Holds("vault"));
    }

    private static AppCredential Credential(DateTimeOffset? ends) => new(
        CredentialOwner.Application,
        "Contoso Expenses",
        "c0000000-0000-0000-0000-000000000001",
        "a1a1a1a1-0000-0000-0000-000000000001",
        AppCredentialKind.Secret,
        "Production",
        "Kx9",
        "e0000000-0000-0000-0000-000000000001",
        Now.AddYears(-1),
        ends);

    private static VaultItem Item(DateTimeOffset? expires, bool enabled = true) => new(
        "kv-contoso-app",
        VaultItemKind.Secret,
        "legacy-api-key",
        "https://kv-contoso-app.vault.azure.net/secrets/legacy-api-key",
        enabled,
        expires,
        new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero),
        "text/plain");

    private static string Fact(ExpiryRowViewModel row, string label) => row.Facts.Where(fact => fact.Label == label).Select(fact => $"{fact.Label} {fact.Value}").Single();
}
