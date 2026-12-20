using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class ManualAnswerTests
{
    [TestMethod]
    public void A_note_is_kept_as_typed_but_made_plain()
    {
        ManualAnswer answer = new(ManualVerdict.Done, "  Two reports.\r\n\tBoth spam,\u0007 deleted.\r\n");

        Assert.AreEqual("Two reports.\n\tBoth spam,  deleted.", answer.Note);
        Assert.AreEqual(ManualVerdict.Done, answer.Verdict);
        Assert.AreEqual(string.Empty, new ManualAnswer(ManualVerdict.Skipped).Note);
        Assert.AreEqual(string.Empty, ManualAnswer.Plain(null));
        Assert.AreEqual(string.Empty, ManualAnswer.Plain(" \r\n "));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \r\n\t")]
    public void Found_something_needs_a_note(string? note) =>
        Assert.ThrowsExactly<ArgumentException>(() => new ManualAnswer(ManualVerdict.Found, note));

    [TestMethod]
    public void A_note_of_up_to_2000_characters_is_taken_and_a_longer_one_is_refused()
    {
        Assert.HasCount(ManualAnswer.LongestNote, new ManualAnswer(ManualVerdict.Found, new string('a', ManualAnswer.LongestNote)).Note);
        Assert.ThrowsExactly<ArgumentException>(() => new ManualAnswer(ManualVerdict.Done, new string('a', ManualAnswer.LongestNote + 1)));
    }

    [TestMethod]
    public void Two_answers_alike_are_equal() =>
        Assert.AreEqual(new ManualAnswer(ManualVerdict.Found, "Phishing."), new ManualAnswer(ManualVerdict.Found, " Phishing. "));
}
