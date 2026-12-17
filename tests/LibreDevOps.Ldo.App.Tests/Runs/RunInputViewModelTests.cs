using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunInputViewModelTests
{
    // Each kind is named, shows what goes in it, and says why something typed is not one.
    [TestMethod]
    [DataRow(RunInputKind.Device, "Device", "lt-con-0142", "lt con", "A device name is")]
    [DataRow(RunInputKind.User, "User", "a.fraser@contoso.example", "a fraser", "A sign-in name is")]
    [DataRow(RunInputKind.Ip, "IP address", "203.0.113.42", "203.0.113", "That is not an IPv4 or IPv6 address.")]
    [DataRow(RunInputKind.Incident, "Incident", "4127", "INC-4127", "An incident number is digits alone.")]
    [DataRow(RunInputKind.Hash, "File hash", "MD5, SHA-1 or SHA-256", "abc", "A hash is 32, 40 or 64 hex digits")]
    [DataRow(RunInputKind.Text, "Text", "256 letters", "two\nlines", "Up to 256 letters, on one line.")]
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
