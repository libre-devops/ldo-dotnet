using System.Text;
using Azure.Identity;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;

[TestClass]
public sealed class SignInRecordsTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), "ldo-records-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public async Task A_record_kept_in_a_folder_is_read_back_and_forgotten()
    {
        SignInRecords records = new(folder);
        AuthenticationRecord record = await RecordAsync("alex@contoso.example");

        await records.SaveAsync("contoso", record, CancellationToken.None);
        AuthenticationRecord? read = await records.LoadAsync("contoso", CancellationToken.None);
        records.Delete("contoso");

        Assert.AreEqual("alex@contoso.example", read?.Username);
        Assert.IsEmpty(Directory.GetFiles(folder));
        Assert.IsNull(await records.LoadAsync("contoso", CancellationToken.None));
    }

    [TestMethod]
    public async Task A_new_record_replaces_the_old_and_leaves_no_temporary_file()
    {
        SignInRecords records = new(folder);

        await records.SaveAsync("contoso", await RecordAsync("first@contoso.example"), CancellationToken.None);
        await records.SaveAsync("contoso", await RecordAsync("second@contoso.example"), CancellationToken.None);

        Assert.AreEqual("second@contoso.example", (await records.LoadAsync("contoso", CancellationToken.None))?.Username);
        Assert.AreEqual("contoso.json", string.Join(' ', Directory.GetFiles(folder).Select(Path.GetFileName)));
    }

    [TestMethod]
    [DataRow("not json at all")]
    [DataRow("""{"username":"a","authority":"b","homeAccountId":"c","tenantId":"d","clientId":"e","version":"9.9"}""")]
    public async Task A_record_that_cannot_be_read_counts_as_none(string text)
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Join(folder, "contoso.json"), text);

        Assert.IsNull(await new SignInRecords(folder).LoadAsync("contoso", CancellationToken.None));
    }

    [TestMethod]
    public async Task Without_a_folder_records_are_kept_in_memory_only()
    {
        SignInRecords records = new(null);

        await records.SaveAsync("contoso", await RecordAsync("alex@contoso.example"), CancellationToken.None);
        AuthenticationRecord? kept = await records.LoadAsync("contoso", CancellationToken.None);
        records.Delete("contoso");

        Assert.AreEqual("alex@contoso.example", kept?.Username);
        Assert.IsNull(await records.LoadAsync("contoso", CancellationToken.None));
        Assert.IsFalse(Directory.Exists(folder));
    }

    [TestMethod]
    [DataRow("../escape")]
    [DataRow("a/b")]
    [DataRow("")]
    [DataRow(".hidden")]
    [DataRow("name\n")]
    public void A_name_that_is_not_plain_cannot_name_a_record(string name) =>
        Assert.ThrowsExactly<InputException>(() => new SignInRecords(folder).Delete(name));

    private static async Task<AuthenticationRecord> RecordAsync(string username)
    {
        string json = $$"""{"username":"{{username}}","authority":"login.microsoftonline.com","homeAccountId":"o.t","tenantId":"t","clientId":"c","version":"1.0"}""";
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
        return await AuthenticationRecord.DeserializeAsync(stream);
    }
}
