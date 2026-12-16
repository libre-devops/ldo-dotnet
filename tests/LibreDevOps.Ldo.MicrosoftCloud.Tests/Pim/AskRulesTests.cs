using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class AskRulesTests
{
    private static readonly RoleKey Role = RoleKey.Of(PimArea.Entra, "d1", "/");

    [TestMethod]
    public void A_plain_activation_has_no_problems() =>
        Assert.IsEmpty(Check(Activate(" Triage of incident 42 ", "8h", " INC42 ", " ServiceNow ")));

    [TestMethod]
    public void An_activation_with_no_duration_takes_the_longest_and_has_no_problems() =>
        Assert.IsEmpty(Check(Activate("Triage", null, null, null)));

    [TestMethod]
    public void An_activation_says_why() =>
        Assert.AreEqual("Reason: An activation says why. / Say why you need the role: PIM records it.", Only(Check(Activate("   ", null, null, null))));

    [TestMethod]
    [DataRow("line one\nline two", AskField.Reason, "The reason is one line of text.")]
    public void A_reason_is_one_line(string reason, AskField field, string text) =>
        Assert.AreEqual($"{field}: {text} / ", Only(Check(Activate(reason, null, null, null))));

    [TestMethod]
    public void A_reason_has_a_limit()
    {
        Assert.AreEqual("Reason: The reason is longer than 500 characters. / ", Only(Check(Activate(new string('a', 501), null, null, null))));
        Assert.IsEmpty(Check(Activate(new string('a', 500), null, null, null)));
    }

    [TestMethod]
    public void A_ticket_and_its_system_are_one_line_and_a_system_needs_a_ticket()
    {
        Assert.AreEqual("Ticket: A ticket's number is one line of text. / ", Only(Check(Activate("Why", null, "INC\t42", null))));
        Assert.AreEqual("TicketSystem: A ticket system's name is one line of text. / ", Only(Check(Activate("Why", null, "INC42", "Service\u007fNow"))));
        Assert.AreEqual("TicketSystem: A ticket system is named only with the ticket's number. / ", Only(Check(Activate("Why", null, "  ", "ServiceNow"))));
    }

    [TestMethod]
    [DataRow("90s")]
    [DataRow("90 s")]
    [DataRow("PT30S")]
    public void A_role_is_activated_for_whole_minutes(string duration) =>
        Assert.AreEqual("Duration: A role is activated for whole minutes. / Use, for example, 8h, 30m or 1h30m.", Only(Check(Activate("Why", duration, null, null))));

    [TestMethod]
    public void A_duration_that_cannot_be_read_is_a_problem_of_the_duration() =>
        Assert.AreEqual("Duration: '8' has no unit. / Use, for example, 8h, 30m or 1h30m.", Only(Check(Activate("Why", "8", null, null))));

    [TestMethod]
    public void Every_problem_is_given_at_once_in_the_order_of_the_fields()
    {
        IReadOnlyList<AskProblem> problems = Check(Activate("", "soon", "a\nb", null));

        Assert.AreEqual("Reason Duration Ticket", string.Join(' ', problems.Select(problem => problem.Field)));
    }

    [TestMethod]
    public void A_deactivation_takes_nothing_but_the_roles()
    {
        Assert.IsEmpty(Check(new PimAsk(PimAction.Deactivate, [Role], "", null, null, null)));
        Assert.AreEqual(
            "Reason Duration Ticket TicketSystem",
            string.Join(' ', Check(new PimAsk(PimAction.Deactivate, [Role], " ", "8h", "1", "x")).Select(problem => problem.Field)));
    }

    [TestMethod]
    [DataRow(null, null)]
    [DataRow("   ", null)]
    [DataRow(" INC42 ", "INC42")]
    public void What_is_sent_is_trimmed(string? typed, string? sent) =>
        Assert.AreEqual(sent, AskRules.Clean(typed));

    private static PimAsk Activate(string reason, string? duration, string? ticket, string? system) =>
        new(PimAction.Activate, [Role], reason, duration, ticket, system);

    private static IReadOnlyList<AskProblem> Check(PimAsk ask) => AskRules.Check(ask, PimOptions.Default);

    private static string Only(IReadOnlyList<AskProblem> problems)
    {
        Assert.HasCount(1, problems);
        return $"{problems[0].Field}: {problems[0].Problem.Text} / {problems[0].Problem.Hint}";
    }
}
