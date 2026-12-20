using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Hunting;

[TestClass]
public sealed class UsedValuesTests
{
    private static readonly HuntInput Devices = new("incidents_Devices", "incidents", "Devices", "Incidents");

    [TestMethod]
    [DataRow("{device}", "device")]
    [DataRow("{Device_2}", "Device_2")]
    [DataRow("web01", null)]
    [DataRow("{device} ", null)]
    [DataRow("{device}{ip}", null)]
    [DataRow("pc-{device}", null)]
    public void A_placeholder_alone_names_an_input(string text, string? input) => Assert.AreEqual(input, UsedValues.InputOf(text));

    [TestMethod]
    public void What_the_run_was_given_is_said_and_one_left_empty_is_empty()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device), new RunInput("other", RunInputKind.Device, Optional: true)]);
        inputs.Give(new Dictionary<string, string> { ["device"] = "web01" });
        List<StepFact> facts = [];

        Assert.AreEqual("web01||", $"{UsedValues.Given("device", inputs, facts)}|{UsedValues.Given("other", inputs, facts)}|{UsedValues.Given("unknown", inputs, facts)}");
        Assert.AreEqual(
            "input: device: web01|input: other: empty (no value entered)|input: unknown: empty (no value entered)",
            string.Join('|', facts.Select(fact => $"{fact.Label}: {fact.Value}")));
    }

    [TestMethod]
    public void A_column_gives_its_values_once_each_trimmed_with_a_lists_items_each_a_value()
    {
        StepTable table = new(["Id", "Devices"], [["1", ""], ["2", ""], ["3", ""]])
        {
            Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>(StringComparer.Ordinal)
            {
                ["Devices"] = [["web01", " web02 "], [], ["web01", "  "]],
            },
        };
        List<StepFact> facts = [];

        IReadOnlyList<string> values = UsedValues.Of(Devices with { Column = "devices" }, new StepOutcome(Words("Incidents."), [], table), facts);

        Assert.AreEqual("web01 web02", string.Join(' ', values));
        Assert.AreEqual("input: incidents_Devices: 2 values from Incidents", $"{facts[0].Label}: {facts[0].Value}");
    }

    [TestMethod]
    public void One_value_a_step_that_did_not_run_and_one_with_no_table_are_said_as_such()
    {
        List<StepFact> facts = [];

        IReadOnlyList<string> one = UsedValues.Of(Devices, new StepOutcome(Words("Incidents."), [], new StepTable(["Devices"], [["web01"]])), facts);
        IReadOnlyList<string> none = UsedValues.Of(Devices, null, facts);
        IReadOnlyList<string> empty = UsedValues.Of(Devices, new StepOutcome(Words("Incidents."), []), facts);

        Assert.AreEqual((1, 0, 0), (one.Count, none.Count, empty.Count));
        Assert.AreEqual(
            "incidents_Devices: 1 value from Incidents|incidents_Devices: empty list (Incidents didn't run)|incidents_Devices: 0 values from Incidents",
            string.Join('|', facts.Select(fact => fact.Value)));
    }

    [TestMethod]
    public void A_column_the_table_does_not_have_is_the_runbooks_mistake()
    {
        ConfigException error = Assert.ThrowsExactly<ConfigException>(
            () => UsedValues.Of(Devices with { Column = "Device" }, new StepOutcome(Words("Incidents."), [], new StepTable(["Id", "Devices"], [])), []));

        Assert.AreEqual((CloudTexts.HuntingUsedNoColumn.Id, CloudTexts.HuntingUsedNoColumnHint.Id), (error.What.Code, error.Hint?.Code));
        Assert.AreEqual("Incidents has no Device column. Available columns: Id, Devices.", error.What.ToString());
    }

    private static Phrase Words(string text) => CoreTexts.Written.With(new TextValue("text", text));
}
