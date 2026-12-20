using LibreDevOps.Ldo.App.Builder;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class StepOrderTests
{
    [TestMethod]
    public void Each_step_waits_for_the_sign_in_or_role_before_it_and_a_record_for_the_checks()
    {
        BuilderStepViewModel[] steps =
        [
            Step("sign-in", "sign-in"),
            Step("incidents", "early"),
            Step("pim", "pim"),
            Step("hunt", "a"),
            Step("incidents", "b"),
            Step("pim-read", "roles"),
            Step("jira", "jira"),
            Step("pim", "pim-2"),
            Step("hunt", "c"),
            Step("jira", "jira-2"),
            Step("jira-issue", "raise"),
        ];

        IReadOnlyList<IReadOnlyList<string>> after = StepOrder.After(steps);

        Assert.AreEqual(
            "|sign-in|sign-in|pim|pim|pim|early a b|pim|pim-2|early a b c|early a b c",
            string.Join('|', after.Select(ids => string.Join(' ', ids))));
    }

    // A Jira step records what every step that lists rows found: a stale tables check and a
    // Defender for Cloud check as much as a hunt. One it did not wait for would run beside it and
    // be left out of the record.
    [TestMethod]
    public void A_record_waits_for_every_kind_of_step_that_lists_rows()
    {
        string[] checks = ["hunt", "incidents", "alerts", "devices", "expiry", "approvals", "ingestion", "defender-for-cloud", "cases", "pivot", "device-checks", "incident", "detections", "conditional-access"];
        BuilderStepViewModel[] steps = [Step("sign-in", "sign-in"), .. checks.Select(kind => Step(kind, kind)), Step("pim-read", "roles"), Step("jira-check", "token"), Step("jira", "jira"), Step("jira-issue", "raise")];

        IReadOnlyList<IReadOnlyList<string>> after = StepOrder.After(steps);

        Assert.AreEqual(string.Join(' ', checks), string.Join(' ', after[^2]));
        Assert.AreEqual(string.Join(' ', checks), string.Join(' ', after[^1]));
        Assert.IsTrue(steps.Where(step => checks.Contains(step.Kind)).All(step => step.IsCheck && step.FindsRows));
        Assert.IsFalse(steps.Where(step => !checks.Contains(step.Kind)).Any(step => step.IsCheck));
    }

    // A manual check sends nothing, so it waits for no sign-in or role: the person makes it while the
    // rest run. It is a check all the same, which a record waits for, though it lists no rows.
    [TestMethod]
    public void A_manual_check_waits_for_nothing_and_a_record_waits_for_it()
    {
        BuilderStepViewModel[] steps = [Step("sign-in", "sign-in"), Step("pim", "pim"), Step("manual", "mailbox"), Step("hunt", "a"), Step("jira", "jira")];

        IReadOnlyList<IReadOnlyList<string>> after = StepOrder.After(steps);

        Assert.AreEqual("|sign-in||pim|mailbox a", string.Join('|', after.Select(ids => string.Join(' ', ids))));
        Assert.AreEqual((true, false), (steps[2].IsCheck, steps[2].FindsRows));
    }

    // An HTTP request signs in to its own API, so it waits for no sign-in or role either; it lists
    // rows, so a record after it waits for it.
    [TestMethod]
    public void An_http_request_waits_for_nothing_and_a_record_waits_for_it()
    {
        BuilderStepViewModel[] steps = [Step("sign-in", "sign-in"), Step("pim", "pim"), Step("http", "changes"), Step("hunt", "a"), Step("jira", "jira")];

        IReadOnlyList<IReadOnlyList<string>> after = StepOrder.After(steps);

        Assert.AreEqual("|sign-in||pim|changes a", string.Join('|', after.Select(ids => string.Join(' ', ids))));
        Assert.AreEqual((true, true), (steps[2].IsCheck, steps[2].FindsRows));
    }

    [TestMethod]
    [DataRow("Morning MDE check", "", "morning-mde-check")]
    [DataRow("  Défense & co!! ", "", "d-fense-co")]
    [DataRow("Morning", "morning", "morning-2")]
    [DataRow("Morning", "morning morning-2", "morning-3")]
    [DataRow("!!!", "", "my-runbook")]
    [DataRow("", "my-runbook", "my-runbook-2")]
    public void An_id_is_made_from_a_name_and_none_is_taken_twice(string name, string taken, string id) =>
        Assert.AreEqual(id, StepOrder.IdFor(name, taken.Split(' ', StringSplitOptions.RemoveEmptyEntries)));

    [TestMethod]
    public void A_long_name_makes_an_id_of_at_most_64_with_room_for_its_number()
    {
        string name = new('a', 80);

        string first = StepOrder.IdFor(name, []);
        string second = StepOrder.IdFor(name, [first]);

        Assert.AreEqual((64, 64), (first.Length, second.Length));
        Assert.EndsWith("-2", second);
    }

    private static BuilderStepViewModel Step(string kind, string id) => BuilderStepViewModel.New(StepBlock.Of(kind), id);
}

[TestClass]
public sealed class DropPlaceTests
{
    [TestMethod]
    [DataRow(-5.0, 0)]
    [DataRow(20.0, 1)]
    [DataRow(60.0, 2)]
    [DataRow(500.0, 3)]
    public void A_step_goes_before_the_first_card_whose_middle_is_below_the_mouse(double down, int place) =>
        Assert.AreEqual(place, DropPlace.Index([10, 50, 90], down));
}
