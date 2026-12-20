using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class RetryRulesTests
{
    [TestMethod]
    [DataRow(200, false)]
    [DataRow(201, true)]
    [DataRow(204, true)]
    public void A_success_is_done(int status, bool write) =>
        Assert.AreEqual(NextStep.Done, Decide(write, 1, false, AttemptResult.Answered(status)).Step);

    [TestMethod]
    [DataRow(false, 1)]
    [DataRow(true, 1)]
    [DataRow(false, 4)]
    [DataRow(true, 4)]
    public void The_first_401_is_answered_with_a_new_token_and_no_wait_even_at_the_last_send(bool write, int sends)
    {
        RetryDecision decision = Decide(write, sends, false, AttemptResult.Answered(401));

        Assert.AreEqual(NextStep.SendWithNewToken, decision.Step);
        Assert.AreEqual(TimeSpan.Zero, decision.Wait);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void A_second_401_fails(bool write) =>
        Assert.AreEqual(NextStep.Fail, Decide(write, 1, true, AttemptResult.Answered(401)).Step);

    [TestMethod]
    [DataRow(401, false)]
    [DataRow(401, true)]
    [DataRow(403, false)]
    [DataRow(403, true)]
    public void A_demand_for_a_stronger_sign_in_is_never_answered(int status, bool write) =>
        Assert.AreEqual(NextStep.Fail, Decide(write, 1, false, AttemptResult.Answered(status, hasClaimsChallenge: true)).Step);

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void A_429_is_waited_out_and_sent_again_until_the_fourth_send(bool write)
    {
        Assert.AreEqual(NextStep.WaitThenSend, Decide(write, 1, false, AttemptResult.Answered(429)).Step);
        Assert.AreEqual(NextStep.WaitThenSend, Decide(write, 3, false, AttemptResult.Answered(429)).Step);
        Assert.AreEqual(NextStep.Fail, Decide(write, 4, false, AttemptResult.Answered(429)).Step);
    }

    [TestMethod]
    [DataRow(408)]
    [DataRow(500)]
    [DataRow(502)]
    [DataRow(503)]
    [DataRow(504)]
    public void A_read_is_sent_again_after_a_status_that_may_pass_and_a_write_is_not(int status)
    {
        Assert.AreEqual(NextStep.WaitThenSend, Decide(false, 1, false, AttemptResult.Answered(status)).Step);
        Assert.AreEqual(NextStep.Fail, Decide(false, 4, false, AttemptResult.Answered(status)).Step);
        Assert.AreEqual(NextStep.Fail, Decide(true, 1, false, AttemptResult.Answered(status)).Step);
    }

    [TestMethod]
    [DataRow(400)]
    [DataRow(403)]
    [DataRow(404)]
    [DataRow(409)]
    [DataRow(501)]
    public void Any_other_status_fails_at_once(int status)
    {
        Assert.AreEqual(NextStep.Fail, Decide(false, 1, false, AttemptResult.Answered(status)).Step);
        Assert.AreEqual(NextStep.Fail, Decide(true, 1, false, AttemptResult.Answered(status)).Step);
    }

    [TestMethod]
    public void No_answer_is_tried_again_for_a_read_until_the_fourth_send()
    {
        Assert.AreEqual(NextStep.WaitThenSend, Decide(false, 1, false, AttemptResult.NoAnswer).Step);
        Assert.AreEqual(NextStep.WaitThenSend, Decide(false, 3, false, AttemptResult.NoAnswer).Step);
        Assert.AreEqual(NextStep.Fail, Decide(false, 4, false, AttemptResult.NoAnswer).Step);
    }

    [TestMethod]
    public void A_write_with_no_answer_is_never_sent_again()
    {
        Assert.AreEqual(NextStep.Fail, Decide(true, 1, false, AttemptResult.NoAnswer).Step);
        Assert.AreEqual(NextStep.Fail, Decide(true, 1, false, AttemptResult.TimedOut).Step);
    }

    [TestMethod]
    public void A_read_that_ran_out_of_time_is_tried_again_until_the_fourth_send()
    {
        Assert.AreEqual(NextStep.WaitThenSend, Decide(false, 1, false, AttemptResult.TimedOut).Step);
        Assert.AreEqual(TimeSpan.FromSeconds(4), Decide(false, 3, false, AttemptResult.TimedOut).Wait);
        Assert.AreEqual(NextStep.Fail, Decide(false, 4, false, AttemptResult.TimedOut).Step);
    }

    // A long question, such as a hunting query: out of time is final, a failed connection is not.
    [TestMethod]
    public void Where_the_limits_say_so_a_read_that_ran_out_of_time_fails_at_once_and_one_with_no_connection_is_still_tried_again()
    {
        HttpLimits once = HttpLimits.Default with { SendAgainAfterTimeout = false };

        Assert.AreEqual(NextStep.Fail, RetryRules.Decide(Resend.WhenSafe, 1, false, AttemptResult.TimedOut, once, TimeSpan.Zero).Step);
        Assert.AreEqual(NextStep.WaitThenSend, RetryRules.Decide(Resend.WhenSafe, 1, false, AttemptResult.NoAnswer, once, TimeSpan.Zero).Step);
        Assert.AreEqual(NextStep.WaitThenSend, RetryRules.Decide(Resend.WhenSafe, 1, false, AttemptResult.Answered(429), once, TimeSpan.Zero).Step);
        Assert.AreEqual(NextStep.Fail, RetryRules.Decide(Resend.OnlyWhenRefused, 1, false, AttemptResult.TimedOut, once, TimeSpan.Zero).Step);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void A_certificate_that_is_not_trusted_fails_at_once(bool write) =>
        Assert.AreEqual(NextStep.Fail, Decide(write, 1, false, AttemptResult.CertificateFailure).Step);

    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(2, 2)]
    [DataRow(3, 4)]
    [DataRow(4, 8)]
    [DataRow(5, 16)]
    [DataRow(6, 30)]
    [DataRow(7, 30)]
    public void The_wait_doubles_from_one_second_and_stops_at_thirty(int sends, int seconds)
    {
        HttpLimits patient = HttpLimits.Default with { MaxSends = 10 };

        RetryDecision decision = RetryRules.Decide(Resend.WhenSafe, sends, false, AttemptResult.Answered(503), patient, TimeSpan.Zero);

        Assert.AreEqual(TimeSpan.FromSeconds(seconds), decision.Wait);
    }

    [TestMethod]
    public void The_random_extra_is_added_to_a_backoff_and_not_to_a_wait_the_service_asked_for()
    {
        TimeSpan extra = TimeSpan.FromMilliseconds(250);
        AttemptResult asked = AttemptResult.Answered(429, retryAfter: TimeSpan.FromSeconds(7));

        Assert.AreEqual(TimeSpan.FromMilliseconds(1250), RetryRules.Decide(Resend.WhenSafe, 1, false, AttemptResult.Answered(429), HttpLimits.Default, extra).Wait);
        Assert.AreEqual(TimeSpan.FromSeconds(7), RetryRules.Decide(Resend.WhenSafe, 1, false, asked, HttpLimits.Default, extra).Wait);
    }

    [TestMethod]
    [DataRow(7, 7)]
    [DataRow(120, 120)]
    [DataRow(3600, 120)]
    [DataRow(-5, 0)]
    public void A_wait_the_service_asks_for_is_kept_up_to_two_minutes(int asked, int waited)
    {
        AttemptResult result = AttemptResult.Answered(429, retryAfter: TimeSpan.FromSeconds(asked));

        Assert.AreEqual(TimeSpan.FromSeconds(waited), Decide(true, 1, false, result).Wait);
    }

    private static RetryDecision Decide(bool write, int sends, bool tokenAlreadyRenewed, AttemptResult result) =>
        RetryRules.Decide(write ? Resend.OnlyWhenRefused : Resend.WhenSafe, sends, tokenAlreadyRenewed, result, HttpLimits.Default, TimeSpan.Zero);
}
