using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class RunTextTests
{
    private static readonly RunInputs Device = new([new RunInput("device", RunInputKind.Device), new RunInput("ip", RunInputKind.Ip, Optional: true)]);

    [TestMethod]
    public void The_names_are_read_once_each_in_the_order_they_first_come()
    {
        Assert.AreEqual("device ip date", string.Join(' ', RunText.Names("Investigate {device} at {ip}, {date} ({device})")));
        Assert.IsEmpty(RunText.Names("No placeholders here"));
    }

    // Braces round anything an input couldn't be named are text: JSON, a sum, an empty pair.
    [TestMethod]
    [DataRow("{}")]
    [DataRow("{ device }")]
    [DataRow("{1st}")]
    [DataRow("{a-b}")]
    [DataRow("{device")]
    [DataRow("device}")]
    [DataRow("{\"key\": 1}")]
    public void Braces_round_anything_but_a_name_are_text(string text)
    {
        Assert.IsEmpty(RunText.Names(text));
        Assert.AreEqual(text, RunText.Fill(text, new Dictionary<string, string> { ["device"] = "web01" }));
    }

    [TestMethod]
    public void A_run_fills_its_inputs_the_date_and_the_runbook_and_an_optional_input_left_empty_is_empty()
    {
        RunInputs inputs = new(Device.Asked);
        inputs.Give(new Dictionary<string, string> { ["device"] = "lt-con-0142" });

        string filled = RunText.Fill("{runbook}: {device} [{ip}] on {date}", RunText.Values("Look into a device", "2026-12-20", inputs));

        Assert.AreEqual("Look into a device: lt-con-0142 [] on 2026-12-20", filled);
    }

    [TestMethod]
    public void A_name_with_no_value_stays_as_written()
    {
        string filled = RunText.Fill("{device} and {owner}", new Dictionary<string, string> { ["device"] = "web01" });

        Assert.AreEqual("web01 and {owner}", filled);
    }

    // A runbook that asks for an input named date has that in its text, not the day.
    [TestMethod]
    public void An_input_named_as_a_built_in_wins_over_it()
    {
        RunInputs inputs = new([new RunInput("date", RunInputKind.Text), new RunInput("runbook", RunInputKind.Text)]);
        inputs.Give(new Dictionary<string, string> { ["date"] = "last week", ["runbook"] = "theirs" });

        IReadOnlyDictionary<string, string> values = RunText.Values("Mine", "2026-12-20", inputs);

        Assert.AreEqual(("last week", "theirs"), (values["date"], values["runbook"]));
    }

    // Text of one line never takes a note: its placeholder stays as written, and a built-in it hid is back.
    [TestMethod]
    public void A_note_is_a_value_only_where_notes_are_asked_for()
    {
        RunInputs inputs = new([new RunInput("handover", RunInputKind.Note), new RunInput("date", RunInputKind.Note), new RunInput("device", RunInputKind.Device)]);
        inputs.Give(new Dictionary<string, string> { ["handover"] = "Host isolated.\nOPS-123", ["date"] = "Last night", ["device"] = "web01" });

        IReadOnlyDictionary<string, string> all = RunText.Values("Mine", "2026-12-20", inputs);
        IReadOnlyDictionary<string, string> line = RunText.Values("Mine", "2026-12-20", inputs, notes: false);

        Assert.AreEqual(("Host isolated.\nOPS-123", "Last night", "web01"), (all["handover"], all["date"], all["device"]));
        Assert.AreEqual((false, "2026-12-20", "web01"), (line.ContainsKey("handover"), line["date"], line["device"]));
        Assert.AreEqual("{handover} on 2026-12-20", RunText.Fill("{handover} on {date}", line));
    }

    [TestMethod]
    public void The_names_a_runbook_knows_are_its_inputs_then_the_two_built_in_each_once()
    {
        Assert.AreEqual("device date runbook", string.Join(' ', RunText.Known(["device", "date"])));
        Assert.AreEqual("date runbook", string.Join(' ', RunText.Known([])));
        Assert.AreEqual(("date", "runbook", "{device}"), (RunText.DateName, RunText.RunbookName, RunText.Placeholder("device")));
        Assert.HasCount(2, RunText.BuiltIn);
    }

    [TestMethod]
    public void A_name_neither_an_input_nor_built_in_is_unknown()
    {
        Assert.AreEqual("devise owner", string.Join(' ', RunText.Unknown("{devise} {date} {owner} {runbook} {devise}", ["device"])));
        Assert.IsEmpty(RunText.Unknown("{device} on {date}", ["device"]));
    }

    [TestMethod]
    public void Nothing_is_taken_as_null()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => RunText.Names(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => RunText.Known(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => RunText.Fill(null!, new Dictionary<string, string>()));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => RunText.Fill("{a}", null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => RunText.Values(null!, "2026-12-20", RunInputs.None));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => RunText.Values("Mine", null!, RunInputs.None));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => RunText.Values("Mine", "2026-12-20", null!));
    }
}
