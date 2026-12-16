using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class MachineNamesTests
{
    [TestMethod]
    [DataRow("web01", "web01")]
    [DataRow(" web01.corp.example. ", "web01.corp.example")]
    [DataRow("WS_01-a", "WS_01-a")]
    public void A_host_name_or_fqdn_is_let_in_trimmed(string typed, string kept) => Assert.AreEqual(kept, MachineNames.Host(typed));

    [TestMethod]
    [DataRow("")]
    [DataRow("web 01")]
    [DataRow("web01' or 1 eq 1")]
    [DataRow("-web01")]
    [DataRow("web\n01")]
    [DataRow("web01)")]
    public void Anything_else_is_refused_before_it_reaches_a_query(string typed)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => MachineNames.Host(typed));

        Assert.AreEqual("machine.name.bad", error.What.Code);
        Assert.AreEqual("machine.name.bad.hint", error.Hint?.Code);
    }

    [TestMethod]
    public void The_fqdn_is_tried_then_its_short_name()
    {
        Assert.AreEqual("web01.corp.example web01", string.Join(' ', MachineNames.Candidates("web01.corp.example")));
        Assert.AreEqual("web01", string.Join(' ', MachineNames.Candidates("web01.")));
        Assert.AreEqual("web01", MachineNames.FirstLabel(" web01.corp.example "));
    }

    [TestMethod]
    public void Names_typed_or_pasted_are_split_and_repeats_dropped_keeping_the_first_spelling() =>
        Assert.AreEqual("Web01 web02 db01.corp", string.Join(' ', MachineNames.Split("Web01, web02\r\nweb01;db01.corp\tWEB02 web01.")));

    [TestMethod]
    public void A_quote_inside_an_odata_string_is_doubled() => Assert.AreEqual("'it''s'", MachineNames.Quoted("it's"));
}
