using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Hunting;

[TestClass]
public sealed class HuntInputTests
{
    [TestMethod]
    [DataRow("alerts_Device", true)]
    [DataRow("_devices2", true)]
    [DataRow("Devices", true)]
    [DataRow("2devices", false, DisplayName = "a digit first")]
    [DataRow("alert-devices", false, DisplayName = "a hyphen")]
    [DataRow("alert devices", false, DisplayName = "a space")]
    [DataRow("where", false, DisplayName = "one of KQL's own words")]
    [DataRow("dynamic", false, DisplayName = "a KQL type")]
    [DataRow("", false, DisplayName = "nothing")]
    [DataRow("a\n", false, DisplayName = "a line break after it")]
    public void A_list_is_named_as_a_kql_name_that_is_not_one_of_kqls_own_words(string name, bool may) =>
        Assert.AreEqual(may, HuntInput.IsName(name));

    [TestMethod]
    public void A_name_longer_than_sixty_three_letters_is_refused() =>
        Assert.AreEqual((true, false), (HuntInput.IsName(new string('a', 63)), HuntInput.IsName(new string('a', 64))));

    [TestMethod]
    public void A_value_given_at_run_is_an_escaped_string_on_a_line_of_its_own_and_one_no_string_can_hold_is_refused()
    {
        Assert.AreEqual(("let device = \"lt-con\\\"0142\";\n", "let ip = \"\";\n"), (HuntInput.LetText("device", "lt-con\"0142"), HuntInput.LetText("ip", string.Empty)));
        Assert.AreEqual("value", Assert.ThrowsExactly<ArgumentException>(() => HuntInput.LetText("device", "bad\u0001")).ParamName);
    }

    [TestMethod]
    public void A_list_is_a_let_statement_on_a_line_of_its_own() =>
        Assert.AreEqual(("let a = dynamic([\"x\", \"y\"]);\n", "let b = dynamic([]);\n"), (HuntInput.Let("a", ["\"x\"", "\"y\""]), HuntInput.Let("b", [])));

    // Only the name itself counts: in a string, in a comment, or as part of a longer name, it is text.
    [TestMethod]
    [DataRow("DeviceInfo | where DeviceName == handover", true)]
    [DataRow("print strcat(handover, \"x\")", true)]
    [DataRow("DeviceInfo | where DeviceName == \"handover\"", false, DisplayName = "in a string")]
    [DataRow("DeviceInfo // handover\n| take 1", false, DisplayName = "in a comment")]
    [DataRow("DeviceInfo | where DeviceName == handover_2", false, DisplayName = "part of a longer name")]
    [DataRow("DeviceInfo | where DeviceName == Handover", false, DisplayName = "another case")]
    public void A_query_calls_a_name_only_as_a_name_of_its_own(string query, bool calls) =>
        Assert.AreEqual(calls, HuntInput.IsNamedIn(query, "handover"));
}
