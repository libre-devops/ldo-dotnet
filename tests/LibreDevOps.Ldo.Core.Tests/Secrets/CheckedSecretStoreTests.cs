using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Secrets;

[TestClass]
public sealed class CheckedSecretStoreTests
{
    private const string Name = "ldo-dotnet/atlassian/work";
    private readonly List<string> seen = [];

    [TestMethod]
    public void A_change_that_sticks_is_made_once_and_read_back_once_settled_in_a_turn()
    {
        Losing store = new();
        CheckedSecretStore checkedStore = Checked(store);

        checkedStore.Write(Name, "analyst@contoso.example", "token");
        checkedStore.Delete(Name);

        Assert.AreEqual("turn write settle read given turn delete settle read given", string.Join(' ', seen));
        Assert.IsNull(store.Kept);
    }

    [TestMethod]
    public void A_save_windows_loses_is_made_again_until_it_is_there()
    {
        Losing store = new() { LoseWrites = 2 };

        Checked(store).Write(Name, "analyst@contoso.example", "token");

        Assert.AreEqual((3, "token"), (store.Writes, store.Kept));
        Assert.AreEqual(3, seen.Count(step => step == "settle"));
    }

    [TestMethod]
    public void A_removal_windows_undoes_is_made_again_until_it_is_gone()
    {
        Losing store = new() { Kept = "token", UndoDeletes = 4 };

        Checked(store).Delete(Name);

        Assert.AreEqual(5, store.Deletes);
        Assert.IsNull(store.Kept);
    }

    [TestMethod]
    public void A_change_that_never_sticks_is_said_after_every_try_with_the_turn_given_back()
    {
        Losing saving = new() { LoseWrites = CheckedSecretStore.Tries };
        Losing removing = new() { Kept = "token", UndoDeletes = CheckedSecretStore.Tries };

        ConfigException notSaved = Assert.ThrowsExactly<ConfigException>(() => Checked(saving).Write(Name, "analyst@contoso.example", "token"));
        ConfigException notRemoved = Assert.ThrowsExactly<ConfigException>(() => Checked(removing).Delete(Name));

        Assert.AreEqual($"Windows Credential Manager didn't keep the change to {Name}, after 5 tries.", notSaved.Message);
        Assert.AreEqual(notSaved.Message, notRemoved.Message);
        Assert.AreEqual((5, 5), (saving.Writes, removing.Deletes));
        Assert.AreEqual(2, seen.Count(step => step == "given"));
    }

    [TestMethod]
    public void A_store_that_refuses_is_said_at_once_and_reads_take_no_turn()
    {
        Losing store = new() { Kept = "token", Refuses = true };
        CheckedSecretStore checkedStore = Checked(store);

        Assert.AreEqual("token", checkedStore.Read(Name));
        _ = Assert.ThrowsExactly<ConfigException>(() => checkedStore.Write(Name, "analyst@contoso.example", "other"));

        Assert.AreEqual("read turn given", string.Join(' ', seen));
    }

    [TestMethod]
    public void A_turn_that_could_not_be_had_is_done_without()
    {
        Losing store = new();

        new CheckedSecretStore(store, () => { }, () => null).Write(Name, "analyst@contoso.example", "token");

        Assert.AreEqual("token", store.Kept);
    }

    private CheckedSecretStore Checked(Losing store)
    {
        store.Seen = seen;
        return new CheckedSecretStore(store, () => seen.Add("settle"), () =>
        {
            seen.Add("turn");
            return new Given(seen);
        });
    }

    // One secret, as Windows keeps it while other programs change theirs: the first saves can be
    // lost and the first removals undone, though each says it worked.
    private sealed class Losing : ISecretStore
    {
        public List<string> Seen { get; set; } = [];

        public string? Kept { get; set; }

        public int LoseWrites { get; init; }

        public int UndoDeletes { get; init; }

        public bool Refuses { get; init; }

        public int Writes { get; private set; }

        public int Deletes { get; private set; }

        public string? Read(string name)
        {
            Seen.Add("read");
            return Kept;
        }

        public void Write(string name, string account, string secret)
        {
            if (Refuses)
            {
                throw new ConfigException(CoreTexts.SecretsFailed.With(new TextValue("problem", "Access is denied.")), CoreTexts.SecretsFailedHint.With());
            }

            Seen.Add("write");
            Writes++;
            Kept = Writes > LoseWrites ? secret : Kept;
        }

        public void Delete(string name)
        {
            Seen.Add("delete");
            Deletes++;
            Kept = Deletes > UndoDeletes ? null : Kept;
        }
    }

    private sealed class Given(List<string> seen) : IDisposable
    {
        public void Dispose() => seen.Add("given");
    }
}
