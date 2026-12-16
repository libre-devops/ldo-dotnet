using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Errors;

[TestClass]
public sealed class ProblemTests
{
    private static readonly TextEntry What = new("test.problem.what", "It went wrong for {name}.");
    private static readonly TextEntry Fix = new("test.problem.fix", "Do this.");

    [TestMethod]
    public void A_refusal_keeps_what_the_service_said()
    {
        Problem problem = Problem.From(new ApiException(What.With(new TextValue("name", "web01")), Fix.With()) { Api = "Graph", Status = 403, ServiceCode = "Denied", RequestId = "rid" });

        Assert.AreEqual(new Problem("test.problem.what", "It went wrong for web01.", "Do this.", 403, "Denied", "rid") { Kind = ProblemKind.Refused, HintCode = "test.problem.fix" }, problem);
    }

    [TestMethod]
    public void No_answer_a_sign_in_input_and_the_rest_each_have_their_kind()
    {
        Assert.AreEqual(ProblemKind.NoAnswer, Problem.From(new NotSentAgainException(What.With(new TextValue("name", "x"))) { Api = "Graph" }).Kind);
        Assert.AreEqual(ProblemKind.Input, Problem.From(new InputException(What.With(new TextValue("name", "x")))).Kind);
        Assert.AreEqual(ProblemKind.Input, Problem.From(new ConfigException(What.With(new TextValue("name", "x")))).Kind);
        Assert.AreEqual(ProblemKind.Other, Problem.From(new NotFoundException(What.With(new TextValue("name", "x")))).Kind);
        Assert.AreEqual(ProblemKind.Other, Problem.From(new AuthException(What.With(new TextValue("name", "x")))).Kind);

        Problem signIn = Problem.From(new SignInNeededException(What.With(new TextValue("name", "x"))) { TenantId = "t", Scope = "https://graph.example/.default" });
        Assert.AreEqual(ProblemKind.SignInNeeded, signIn.Kind);
        Assert.AreEqual("https://graph.example/.default", signIn.SignInScope);
        Assert.IsNull(signIn.Hint);
        Assert.IsNull(signIn.HintCode);
    }

    [TestMethod]
    public void A_time_limit_is_no_answer_and_says_to_look_before_trying_again()
    {
        Problem problem = Problem.From(new TaskCanceledException());

        Assert.AreEqual("problem.timed.out", problem.Code);
        Assert.AreEqual(ProblemKind.NoAnswer, problem.Kind);
        Assert.AreEqual("problem.timed.out.hint", problem.HintCode);
    }

    [TestMethod]
    public void Anything_else_is_named_by_its_type_and_never_by_its_text()
    {
        Problem problem = Problem.From(new InvalidOperationException("secret detail"));

        Assert.AreEqual("Something went wrong that the app did not expect (InvalidOperationException).", problem.Text);
        Assert.AreEqual(ProblemKind.Other, problem.Kind);
        Assert.DoesNotContain("secret", problem.Text);
    }
}
