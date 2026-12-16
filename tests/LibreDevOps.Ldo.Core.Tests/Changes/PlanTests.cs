using System.Diagnostics;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Changes;

[TestClass]
public sealed class PlanTests
{
    private readonly FakeTimeProvider clock = new();

    [TestMethod]
    public void A_plan_counts_only_what_would_change_and_is_ready_to_confirm()
    {
        Plan<Row> plan = Make(Row.Will("a"), Row.Same("b"), Row.Alone("c"), Row.Will("d"));

        Assert.AreEqual(2, plan.ToChange);
        Assert.AreEqual(PlanCheck.Ready, plan.Check(clock));
        Assert.HasCount(4, plan.Rows);
        Assert.IsEmpty(plan.LeftOut);
        Assert.AreEqual(clock.GetUtcNow(), plan.PlannedAt);
    }

    [TestMethod]
    public void Two_rows_with_one_key_are_refused() =>
        Assert.ThrowsExactly<ArgumentException>(() => Make(Row.Will("a"), Row.Same("a")));

    [TestMethod]
    public void Confirming_sends_what_would_change_in_order_and_leaves_the_rest()
    {
        Plan<Row> plan = Make(Row.Will("a"), Row.Same("b"), Row.Will("c"), Row.Will("d")).LeaveOut("c");

        ConfirmedPlan<Row> confirmed = plan.Confirm(clock);

        Assert.AreEqual("a d", string.Join(' ', confirmed.ToSend.Select(row => row.Key)));
        Assert.AreEqual("b c", string.Join(' ', confirmed.LeftAlone.Select(row => row.Key)));
        Assert.AreEqual("c", string.Join(' ', confirmed.LeftOut));
        Assert.AreEqual(clock.GetUtcNow(), confirmed.ConfirmedAt);
    }

    [TestMethod]
    public void Leaving_a_row_out_and_putting_it_back_gives_copies_and_changes_nothing_else()
    {
        Plan<Row> plan = Make(Row.Will("a"), Row.Will("b"));

        Plan<Row> without = plan.LeaveOut("a");
        Plan<Row> back = without.PutBack("a");

        Assert.AreEqual(2, plan.ToChange);
        Assert.AreEqual(1, without.ToChange);
        Assert.AreEqual(2, back.ToChange);
        Assert.AreSame(plan.Rows, back.Rows);
        Assert.AreEqual(plan.PlannedAt, without.PlannedAt);
    }

    [TestMethod]
    public void A_row_the_plan_does_not_have_cannot_be_left_out_or_put_back()
    {
        Plan<Row> plan = Make(Row.Will("a"));

        Assert.AreEqual("change.no.such.row", Assert.ThrowsExactly<InputException>(() => plan.LeaveOut("z")).Code);
        Assert.AreEqual("change.no.such.row", Assert.ThrowsExactly<InputException>(() => plan.PutBack("z")).Code);
    }

    [TestMethod]
    public void A_plan_with_nothing_to_change_cannot_be_confirmed()
    {
        Plan<Row> plan = Make(Row.Same("a"), Row.Will("b")).LeaveOut("b");

        Assert.AreEqual(PlanCheck.NothingToChange, plan.Check(clock));
        Assert.AreEqual("change.nothing", Assert.ThrowsExactly<InputException>(() => plan.Confirm(clock)).Code);
    }

    [TestMethod]
    public void Twenty_changes_may_go_in_one_go_and_twenty_one_may_not_until_one_is_left_out()
    {
        Plan<Row> twenty = Make([.. Enumerable.Range(1, 20).Select(number => Row.Will($"r{number}"))]);
        Plan<Row> more = Make([.. Enumerable.Range(1, 21).Select(number => Row.Will($"r{number}"))]);

        InputException error = Assert.ThrowsExactly<InputException>(() => more.Confirm(clock));

        Assert.AreEqual(PlanCheck.Ready, twenty.Check(clock));
        Assert.AreEqual(PlanCheck.TooMany, more.Check(clock));
        Assert.AreEqual("21 changes are planned, and the most in one go is 20.", error.Message);
        Assert.AreEqual("change.too.many.hint", error.Hint?.Code);
        Assert.AreEqual(PlanCheck.Ready, more.LeaveOut("r21").Check(clock));
    }

    [TestMethod]
    public void A_row_that_could_not_be_planned_holds_everything_back_until_it_is_left_out()
    {
        Plan<Row> plan = Make(Row.Will("a"), Row.Unread("b"));

        Assert.AreEqual(PlanCheck.HasProblems, plan.Check(clock));
        Assert.AreEqual("change.has.problems", Assert.ThrowsExactly<InputException>(() => plan.Confirm(clock)).Code);
        Assert.AreEqual(PlanCheck.Ready, plan.LeaveOut("b").Check(clock));
    }

    [TestMethod]
    public void A_plan_goes_stale_five_minutes_after_it_was_made()
    {
        Plan<Row> plan = Make(Row.Will("a"));

        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.AreEqual(PlanCheck.Ready, plan.Check(clock));
        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.AreEqual(PlanCheck.Stale, plan.Check(clock));
        InputException error = Assert.ThrowsExactly<InputException>(() => plan.Confirm(clock));
        Assert.AreEqual("The plan was made more than 5 minutes ago, and things may have changed since.", error.Message);
        Assert.AreEqual(PlanCheck.Stale, plan.LeaveOut("a").PutBack("a").Check(clock));
    }

    [TestMethod]
    public void A_plan_and_every_copy_of_it_are_confirmed_once()
    {
        Plan<Row> plan = Make(Row.Will("a"), Row.Will("b"));
        Plan<Row> copy = plan.LeaveOut("b");

        plan.Confirm(clock);

        Assert.AreEqual(PlanCheck.AlreadyConfirmed, plan.Check(clock));
        Assert.AreEqual(PlanCheck.AlreadyConfirmed, copy.Check(clock));
        Assert.AreEqual("change.confirmed", Assert.ThrowsExactly<InputException>(() => copy.Confirm(clock)).Code);
    }

    [TestMethod]
    public void The_span_it_was_planned_in_is_kept_for_the_changes_to_link_to()
    {
        ActivityContext span = new(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);

        Plan<Row> plan = new([Row.Will("a")], clock.GetUtcNow(), span);

        Assert.AreEqual(span, plan.PlannedIn);
        Assert.AreEqual(span, plan.Confirm(clock).PlannedIn);
    }

    private Plan<Row> Make(params Row[] rows) => new(rows, clock.GetUtcNow(), default);
}
