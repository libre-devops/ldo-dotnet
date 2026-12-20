using LibreDevOps.Ldo.App.Builder;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class DurationChipTests
{
    [TestMethod]
    public void A_chip_says_its_durations_words_and_is_chosen_with_it_in_its_row()
    {
        BuilderChoice longest = new(string.Empty, "Maximum");
        BuilderChoice hour = new("1h", "1 hour");
        ChoiceRow row = new([longest, hour], string.Empty, "Duration");
        DurationChip chip = new(hour);
        List<string?> changed = [];
        chip.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Assert.AreEqual(("1h", "1 hour", "Duration: 1 hour", "1 hour"), (chip.Value, chip.Text, chip.Spoken, chip.ToString()));
        Assert.AreEqual((true, null, false), (chip.CanChoose, chip.Tip, chip.IsChosen));

        chip.IsChosen = true;

        Assert.AreEqual(("1h", true), (row.Value, chip.IsChosen));
        Assert.Contains(nameof(DurationChip.IsChosen), changed);

        // A row always has one chosen: clearing it does nothing.
        chip.IsChosen = false;
        Assert.AreEqual("1h", row.Value);
    }

    [TestMethod]
    public void A_chip_is_for_a_duration() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new DurationChip(null!));
}
