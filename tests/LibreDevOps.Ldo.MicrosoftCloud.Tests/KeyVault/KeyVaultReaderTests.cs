using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.KeyVault;

[TestClass]
public sealed class KeyVaultReaderTests : IDisposable
{
    private const string Refused = """{"error": {"code": "Forbidden", "message": "Caller is not authorized to perform action on resource.", "innererror": {"code": "ForbiddenByRbac"}}}""";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly List<Uri> made = [];
    private readonly KeyVaultReader reader;

    public KeyVaultReaderTests() =>
        reader = new KeyVaultReader(
            address =>
            {
                made.Add(address);
                return new ApiClient(KeyVaultApi.Options(address, "ldo-dotnet/0.1.0", HttpLimits.Default), network, new FakeTokens(clock), clock);
            },
            Cloud.Public);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Each_kind_is_listed_with_the_api_version_and_a_certificates_own_secret_and_key_are_left_out()
    {
        network
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "https://kv-app.vault.azure.net/secrets/web", "managed": true, "attributes": {}}, {"id": "https://kv-app.vault.azure.net/secrets/Db", "attributes": {}}, {"id": "https://kv-app.vault.azure.net/secrets/api", "attributes": {}}], "nextLink": null}""")
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "https://kv-app.vault.azure.net/certificates/web", "attributes": {}}]}""")
            .Answer(HttpStatusCode.OK, """{"value": [{"kid": "https://kv-app.vault.azure.net/keys/web", "managed": true, "attributes": {}}, {"kid": "https://kv-app.vault.azure.net/keys/data", "attributes": {}}]}""");

        IReadOnlyList<VaultItem> items = await reader.ItemsAsync("kv-app", [VaultItemKind.Key, VaultItemKind.Secret, VaultItemKind.Certificate, VaultItemKind.Key], CancellationToken.None);

        Assert.AreEqual("Secret api|Secret Db|Certificate web|Key data", string.Join('|', items.Select(item => $"{item.Kind} {item.Name}")));
        Assert.AreEqual(
            "https://kv-app.vault.azure.net/secrets?api-version=7.4 https://kv-app.vault.azure.net/certificates?api-version=7.4 https://kv-app.vault.azure.net/keys?api-version=7.4",
            string.Join(' ', network.Sent.Select(sent => sent.Url.AbsoluteUri)));
    }

    [TestMethod]
    public async Task A_further_page_is_followed_at_the_vaults_own_address_with_its_port_written_out()
    {
        network
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "https://kv-app.vault.azure.net/secrets/one", "attributes": {}}], "nextLink": "https://kv-app.vault.azure.net:443/secrets?api-version=7.4&$skiptoken=abc"}""")
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "https://kv-app.vault.azure.net/secrets/two", "attributes": {}}]}""");

        IReadOnlyList<VaultItem> items = await reader.ItemsAsync("https://kv-app.vault.azure.net/", [VaultItemKind.Secret], CancellationToken.None);

        Assert.AreEqual("one two", string.Join(' ', items.Select(item => item.Name)));
        Assert.AreEqual("https://kv-app.vault.azure.net/secrets?api-version=7.4&$skiptoken=abc", network.Sent[1].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task A_refusal_says_what_reading_a_vault_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, Refused);

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ItemsAsync("kv-app", [VaultItemKind.Secret], CancellationToken.None));

        Assert.AreEqual(("vault.hint.access", 403), (error.Hint?.Code, error.Status));
    }

    [TestMethod]
    public async Task Several_vaults_are_read_at_once_and_one_that_cannot_be_read_is_said_beside_the_rest()
    {
        network
            .AnswerWhen(request => request.RequestUri?.Host == "kv-app.vault.azure.net", HttpStatusCode.OK, """{"value": [{"id": "https://kv-app.vault.azure.net/secrets/b", "attributes": {}}, {"id": "https://kv-app.vault.azure.net/secrets/a", "attributes": {}}]}""")
            .AnswerWhen(request => request.RequestUri?.Host == "kv-locked.vault.azure.net", HttpStatusCode.Forbidden, Refused);

        VaultItems read = await reader.ReadAsync(["kv-app", "kv_wrong", "KV-APP", "kv-locked"], [VaultItemKind.Secret], CancellationToken.None);

        Assert.AreEqual("kv-app a|kv-app b", string.Join('|', read.Items.Select(item => $"{item.Vault} {item.Name}")));
        Assert.AreEqual(1, read.Read);
        Assert.AreEqual("kv_wrong vault.bad.name|kv-locked vault.hint.access", string.Join('|', read.Failed.Select(failure => $"{failure.Vault} {(failure.Error.Code == "vault.bad.name" ? failure.Error.Code : failure.Error.Hint?.Code)}")));
        Assert.HasCount(2, made);
    }

    [TestMethod]
    public async Task A_vault_read_again_keeps_its_one_client()
    {
        network.Answer(HttpStatusCode.OK, """{"value": []}""").Answer(HttpStatusCode.OK, """{"value": []}""");

        await reader.ItemsAsync("kv-app", [VaultItemKind.Secret], CancellationToken.None);
        await reader.ItemsAsync("https://kv-app.vault.azure.net", [VaultItemKind.Secret], CancellationToken.None);

        Assert.HasCount(1, made);
        Assert.HasCount(3, KeyVaultReader.AllKinds);
    }

    [TestMethod]
    public async Task No_vaults_named_reads_nothing()
    {
        VaultItems read = await reader.ReadAsync([], KeyVaultReader.AllKinds, CancellationToken.None);

        Assert.AreEqual((0, 0, 0), (read.Items.Count, read.Read, network.Sent.Count));
    }
}
