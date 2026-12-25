using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Desktop.Secrets;

namespace LibreDevOps.Ldo.Desktop.Tests.Secrets;

// Each test takes a turn of its own name, never the one the ldo tools share, and never touches
// Credential Manager.
[TestClass]
public sealed class KeychainTurnTests
{
    private readonly string name = $@"Local\ldo-test-{Guid.NewGuid():N}";

    [TestMethod]
    public void A_turn_is_held_until_given_back_and_another_program_waits_for_it()
    {
        bool whileHeld;
        using (KeychainTurn first = KeychainTurn.Take(name, TimeSpan.Zero))
        {
            Assert.IsTrue(first.Held);
            whileHeld = Elsewhere(TimeSpan.FromMilliseconds(50));
        }

        Assert.IsFalse(whileHeld, "Another program goes on without the turn once its wait is over.");
        Assert.IsTrue(Elsewhere(TimeSpan.Zero), "The turn is free once given back.");
    }

    [TestMethod]
    public void A_turn_left_by_a_program_that_ended_without_giving_it_back_is_had()
    {
        Thread ended = new(() => _ = KeychainTurn.Take(name, TimeSpan.Zero));
        ended.Start();
        ended.Join();

        using KeychainTurn turn = KeychainTurn.Take(name, TimeSpan.FromSeconds(1));

        Assert.IsTrue(turn.Held);
    }

    [TestMethod]
    public void A_name_that_cannot_be_a_turn_is_done_without()
    {
        using EventWaitHandle other = new(false, EventResetMode.ManualReset, name);

        using KeychainTurn turn = KeychainTurn.Take(name, TimeSpan.Zero);

        Assert.IsFalse(turn.Held);
    }

    [TestMethod]
    public void The_apps_store_checks_its_changes_in_the_turn_the_ldo_tools_share()
    {
        Assert.IsInstanceOfType<CheckedSecretStore>(WindowsCredentialStore.Checked());
        Assert.AreEqual(@"Local\ldo-keychain", KeychainTurn.Shared);
    }

    // Whether another thread, as another program would, gets the turn in the time given.
    private bool Elsewhere(TimeSpan wait)
    {
        bool held = false;
        Thread other = new(() =>
        {
            using KeychainTurn turn = KeychainTurn.Take(name, wait);
            held = turn.Held;
        });
        other.Start();
        other.Join();
        return held;
    }
}
