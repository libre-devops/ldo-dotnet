using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunInputViewModelTests
{
    // Each kind is named, shows what goes in it, and says why something typed is not one.
    [TestMethod]
    [DataRow(RunInputKind.Device, "Device", "lt-con-0142", "lt con", "Enter a valid device name")]
    [DataRow(RunInputKind.User, "User", "a.fraser@contoso.example", "a fraser", "Enter a UPN (name@domain) or an account name")]
    [DataRow(RunInputKind.Ip, "IP address", "203.0.113.42", "203.0.113", "Enter a valid IPv4 or IPv6 address.")]
    [DataRow(RunInputKind.Incident, "Incident", "4127", "INC-4127", "Enter an incident ID (digits only).")]
    [DataRow(RunInputKind.Hash, "File hash", "MD5, SHA-1 or SHA-256", "abc", "Enter an MD5, SHA-1 or SHA-256 hash (32, 40 or 64 hex characters)")]
    [DataRow(RunInputKind.Text, "Text", "256 characters", "two\nlines", "Enter up to 256 characters on a single line.")]
    [DataRow(RunInputKind.Note, "Note", "4,000 characters", "a bell \u0007", "Enter up to 4,000 characters of plain text.")]
    public void Each_kind_is_named_says_what_goes_in_it_and_why_something_typed_is_not_one(RunInputKind kind, string name, string hinted, string wrong, string problem)
    {
        int changes = 0;
        RunInputViewModel field = new(new RunInput("value", kind), () => changes++);

        Assert.AreEqual((name, 0), (field.Label, changes), "Made empty, it tells no one.");
        Assert.Contains(hinted, field.Hint);
        field.Text = wrong;

        Assert.AreEqual((false, true, 1), (field.IsReady, field.HasProblem, changes));
        Assert.StartsWith(problem, field.Problem);
    }

    // A note's box takes several lines, as a line break typed on Windows, and only a note's does.
    [TestMethod]
    public void A_note_takes_several_lines_and_no_other_kind_does()
    {
        RunInputViewModel note = new(new RunInput("handover", RunInputKind.Note), () => { }) { Text = "Host isolated.\r\nWaiting on OPS-123." };
        RunInputViewModel text = new(new RunInput("phrase", RunInputKind.Text), () => { });

        Assert.AreEqual((true, true, false), (note.IsNote, note.IsReady, note.HasProblem));
        Assert.IsFalse(text.IsNote);
    }

    [TestMethod]
    public void One_that_may_be_left_empty_is_ready_empty_and_says_so_in_its_label()
    {
        RunInput ip = new("ip", RunInputKind.Ip, Optional: true);
        RunInputViewModel field = new(ip, () => { });
        RunInputViewModel needed = new(new RunInput("ip", RunInputKind.Ip), () => { });

        Assert.AreEqual(("IP address, optional", true, false), (field.Label, field.IsReady, field.HasProblem));
        Assert.AreEqual("ip, IP address, optional", field.ToString());
        Assert.AreEqual((false, false), (needed.IsReady, needed.HasProblem));
        Assert.AreSame(ip, field.Input);
        Assert.AreEqual("ip", field.Name);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new RunInputViewModel(null!, () => { }));
    }
}
