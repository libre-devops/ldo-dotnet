using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepStagesTests
{
    [TestMethod]
    public void A_line_of_steps_each_waiting_for_the_one_before_takes_a_stage_each()
    {
        IReadOnlyList<StepPlace> places = Place(("pim", []), ("hunt", ["pim"]), ("jira", ["hunt"]));

        Assert.AreEqual("pim | hunt | jira", Shape(places));
        Assert.AreEqual("0/1 0/1 0/1", Lanes(places));
        Assert.AreEqual("|pim|hunt", string.Join('|', places.Select(place => string.Join(',', place.Waits))));
    }

    [TestMethod]
    public void Checks_after_a_sign_in_share_a_stage_one_above_the_other_in_the_order_listed()
    {
        IReadOnlyList<StepPlace> places = Place(("sign-in", []), ("incidents", ["sign-in"]), ("alerts", ["sign-in"]), ("devices", ["sign-in"]));

        Assert.AreEqual("sign-in | incidents alerts devices", Shape(places));
        Assert.AreEqual("0/1 0/3 1/3 2/3", Lanes(places));
    }

    [TestMethod]
    public void A_step_comes_one_stage_after_the_latest_step_it_waits_for()
    {
        IReadOnlyList<StepPlace> places = Place(("sign-in", []), ("alerts", ["sign-in"]), ("hunt", ["sign-in"]), ("jira", ["alerts", "hunt"]), ("pim", ["sign-in"]));

        Assert.AreEqual("sign-in | alerts hunt pim | jira", Shape(places));
        Assert.AreEqual("alerts,hunt", string.Join(',', places[3].Waits));
    }

    [TestMethod]
    public void Steps_that_wait_for_nothing_all_start_together_in_the_first_stage() =>
        Assert.AreEqual("alerts devices | jira", Shape(Place(("alerts", []), ("jira", ["alerts"]), ("devices", []))));

    // A runbook being built may wait for a step moved below it: it is placed as if it did not,
    // and says what it waited for, so the runbook can be drawn and refused to be run.
    [TestMethod]
    [DataRow("later")]
    [DataRow("nowhere")]
    [DataRow("first")]
    public void What_a_step_waits_for_that_is_not_listed_before_it_is_left_out_of_its_place_and_named(string waits)
    {
        IReadOnlyList<StepPlace> places = Place(("first", [waits]), ("later", []));

        Assert.AreEqual("first later", Shape(places));
        Assert.AreEqual((0, waits), (places[0].Waits.Count, places[0].Unknown.Single()));
        Assert.IsEmpty(places[1].Unknown);
    }

    [TestMethod]
    public void A_step_whose_id_is_taken_is_still_placed_and_said_to_be_a_repeat()
    {
        IReadOnlyList<StepPlace> places = Place(("same", []), ("other", ["same"]), ("same", ["other"]));

        Assert.AreEqual("same | other | same", Shape(places));
        Assert.AreEqual("False False True", string.Join(' ', places.Select(place => place.IsRepeat)));
    }

    [TestMethod]
    public void A_step_named_twice_is_waited_for_once()
    {
        IReadOnlyList<StepPlace> places = Place(("alerts", []), ("hunt", ["alerts", "alerts"]));

        Assert.AreEqual("alerts", string.Join(',', places[1].Waits));
    }

    [TestMethod]
    public void No_steps_have_no_places() =>
        Assert.IsEmpty(Place());

    [TestMethod]
    public void It_asks_for_the_steps_and_how_to_read_them()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => StepStages.Of<string>(null!, Id, None));
        Assert.ThrowsExactly<ArgumentNullException>(() => StepStages.Of(["a"], null!, None));
        Assert.ThrowsExactly<ArgumentNullException>(() => StepStages.Of(["a"], Id, null!));

        static string Id(string step) => step;
        static IEnumerable<string> None(string step) => [];
    }

    private static IReadOnlyList<StepPlace> Place(params (string Id, string[] After)[] steps) =>
        StepStages.Of(steps, step => step.Id, step => step.After);

    // The stages from the first, each its steps' ids from the top.
    private static string Shape(IReadOnlyList<StepPlace> places) =>
        string.Join(" | ", places.GroupBy(place => place.Stage).OrderBy(stage => stage.Key).Select(stage => string.Join(' ', stage.OrderBy(place => place.Lane).Select(place => place.Id))));

    private static string Lanes(IReadOnlyList<StepPlace> places) => string.Join(' ', places.Select(place => $"{place.Lane}/{place.LanesInStage}"));
}
