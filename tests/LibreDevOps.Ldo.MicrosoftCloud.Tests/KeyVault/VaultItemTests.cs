using System.Text.Json;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.KeyVault;

[TestClass]
public sealed class VaultItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

    [TestMethod]
    public void A_secret_is_read_by_its_dates_and_state_never_a_value()
    {
        VaultItem item = Read(VaultItemKind.Secret, """
            {"id": "https://kv-app.vault.azure.net/secrets/db-password", "contentType": "text/plain", "value": "never read",
             "attributes": {"enabled": true, "exp": 1767225600, "nbf": 1735689600, "updated": 1734000000}}
            """);

        Assert.AreEqual(
            ("kv-app", VaultItemKind.Secret, "db-password", "https://kv-app.vault.azure.net/secrets/db-password", true, "text/plain"),
            (item.Vault, item.Kind, item.Name, item.Id, item.Enabled, item.ContentType));
        Assert.AreEqual(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), item.Expires);
        Assert.AreEqual(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), item.NotBefore);
        Assert.IsNotNull(item.Updated);
        Assert.DoesNotContain("never read", item.ToString());
    }

    [TestMethod]
    public void A_key_is_named_by_its_kid_and_one_with_no_dates_never_expires()
    {
        VaultItem item = Read(VaultItemKind.Key, """{"kid": "https://kv-app.vault.azure.net/keys/signing/", "attributes": {}}""");

        Assert.AreEqual(("signing", null, null, null, string.Empty), (item.Name, item.Enabled, item.Expires, item.DaysLeft(Now), item.ContentType));
    }

    [TestMethod]
    [DataRow("-5")]
    [DataRow("1e20")]
    [DataRow("\"soon\"")]
    [DataRow("true")]
    public void An_expiry_that_is_not_a_date_is_read_as_none(string exp) =>
        Assert.IsNull(Read(VaultItemKind.Secret, $$$"""{"id": "https://kv-app.vault.azure.net/secrets/s", "attributes": {"exp": {{{exp}}}}}""").Expires);

    [TestMethod]
    [DataRow(36, 1)]
    [DataRow(12, 0)]
    [DataRow(-1, -1)]
    [DataRow(-49, -3)]
    public void Days_left_are_whole_days_counted_down_as_the_other_ldo_tools_count_them(int hours, int days)
    {
        VaultItem item = new("kv-app", VaultItemKind.Secret, "s", "id", true, Now.AddHours(hours), null, null, string.Empty);

        Assert.AreEqual(days, item.DaysLeft(Now));
    }

    private static VaultItem Read(VaultItemKind kind, string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return VaultItem.Read("kv-app", kind, document.RootElement.Clone());
    }
}
