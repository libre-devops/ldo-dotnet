using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class RunInputsTests
{
    private static readonly RunInputs Asked = new([new RunInput("device", RunInputKind.Device), new RunInput("ip", RunInputKind.Ip, Optional: true)]);

    [TestMethod]
    public void Values_are_checked_made_plain_and_kept_by_name_and_one_optional_left_empty_is_empty_text()
    {
        RunInputs inputs = new(Asked.Asked);
        Assert.IsEmpty(inputs.Values);

        inputs.Give(new Dictionary<string, string> { ["device"] = " lt-con-0142 ", ["ip"] = " " });

        Assert.AreEqual("lt-con-0142", inputs.Values["device"]);
        Assert.AreEqual(string.Empty, inputs.Values["ip"]);
    }

    // A run never starts on a value its page would have refused.
    [TestMethod]
    [DataRow("", "203.0.113.42", DisplayName = "one asked for left empty")]
    [DataRow("lt con", "", DisplayName = "one not of its kind")]
    [DataRow("lt-con-0142", "not an address", DisplayName = "an optional one not of its kind")]
    public void Values_that_are_not_right_are_refused_and_what_was_given_before_is_kept(string device, string ip)
    {
        RunInputs inputs = new(Asked.Asked);
        inputs.Give(new Dictionary<string, string> { ["device"] = "web01" });

        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => inputs.Give(new Dictionary<string, string> { ["device"] = device, ["ip"] = ip }));

        Assert.AreEqual("typed", error.ParamName);
        Assert.AreEqual("web01", inputs.Values["device"]);
    }

    [TestMethod]
    public void A_runbook_that_asks_for_nothing_takes_nothing()
    {
        RunInputs none = RunInputs.None;
        none.Give(new Dictionary<string, string> { ["device"] = "ignored" });

        Assert.IsEmpty(none.Asked);
        Assert.IsEmpty(none.Values);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new RunInputs(null!));
    }
}
