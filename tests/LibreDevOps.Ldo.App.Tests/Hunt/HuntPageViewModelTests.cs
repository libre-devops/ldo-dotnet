using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class HuntPageViewModelTests
{
    private const string Clean = "Devices\n| where Name == \"web01\"\n| take 5";

    [TestMethod]
    public void A_clean_query_has_no_problems_and_can_be_run()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean);

        Assert.AreEqual("hunt", page.Id);
        Assert.AreEqual(AppTexts.HuntName.Format(), page.Name);
        Assert.IsFalse(page.HasProblems);
        Assert.IsEmpty(page.Findings);
        Assert.AreEqual(AppTexts.HuntProblemsNone.Format(), page.ProblemsText);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
    }

    [TestMethod]
    public void A_broken_query_lists_what_is_wrong_and_cannot_be_run()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean) { Query = "Devices\n| where Name == \"web01\n| " };

        Assert.IsTrue(page.HasProblems);
        Assert.AreEqual("kql.literal.open kql.pipe.empty", string.Join(' ', page.Findings.Select(finding => finding.Code)));
        Assert.AreEqual(AppTexts.HuntProblemsCount.FormatCount(2), page.ProblemsText);
        Assert.IsFalse(page.RunCommand.CanExecute(null));
    }

    [TestMethod]
    public void Mending_the_query_says_that_it_can_be_run_again()
    {
        HuntPageViewModel page = new(new StubRunner(), "Devices |");
        int told = 0;
        page.RunCommand.CanExecuteChanged += (_, _) => told++;

        page.Query = Clean;

        Assert.IsGreaterThan(0, told);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
    }

    [TestMethod]
    [DataRow("", "1")]
    [DataRow("a", "1")]
    [DataRow("a\nb\nc", "1\n2\n3")]
    [DataRow("a\r\nb\r\n", "1\n2\n3")]
    public void Each_line_of_the_query_gets_a_number(string query, string numbers) =>
        Assert.AreEqual(numbers, new HuntPageViewModel(new StubRunner(), query).LineNumbers);

    [TestMethod]
    public void Before_a_run_it_says_how_to_get_results()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean);

        Assert.IsNull(page.Result);
        Assert.AreEqual(AppTexts.HuntResultsNone.Format(), page.ResultText);
    }

    [TestMethod]
    public async Task Running_sends_the_query_and_shows_the_table_it_gave()
    {
        StubRunner runner = new();
        HuntPageViewModel page = new(runner, Clean);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(Clean, runner.Asked);
        Assert.AreSame(runner.Answer, page.Result);
        Assert.AreEqual(AppTexts.HuntResultsCount.FormatCount(2), page.ResultText);
    }

    [TestMethod]
    public async Task Running_says_how_long_the_service_took_when_that_is_known()
    {
        StubRunner runner = new() { Answer = new HuntResult(["Name"], [["web01"]], TimeSpan.FromMilliseconds(1260)) };
        HuntPageViewModel page = new(runner, Clean);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(AppTexts.HuntResultsTimed.FormatCount(1, new TextValue("seconds", 1.3)), page.ResultText);
    }

    [TestMethod]
    public async Task A_run_that_fails_says_why_and_what_to_do_and_keeps_the_last_table()
    {
        StubRunner runner = new();
        HuntPageViewModel page = new(runner, Clean);
        await page.RunCommand.ExecuteAsync(null);
        runner.Refusal = new ApiException(CloudTexts.HuntingEmpty.With(), CloudTexts.HuntingHintScope.With()) { Api = "Microsoft Graph", Status = 403 };

        await page.RunCommand.ExecuteAsync(null);

        Assert.IsTrue(page.HasError);
        Assert.AreEqual(CloudTexts.HuntingEmpty.With().ToString(), page.ErrorText);
        Assert.AreEqual(CloudTexts.HuntingHintScope.With().ToString(), page.ErrorHint);
        Assert.AreSame(runner.Answer, page.Result);
        Assert.IsFalse(page.IsRunning);
    }

    [TestMethod]
    public async Task A_run_that_works_clears_the_last_failure()
    {
        StubRunner runner = new() { Refusal = new ApiException(CloudTexts.HuntingEmpty.With()) { Api = "Microsoft Graph" } };
        HuntPageViewModel page = new(runner, Clean);
        await page.RunCommand.ExecuteAsync(null);
        runner.Refusal = null;

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual((false, string.Empty), (page.HasError, page.ErrorHint));
        Assert.IsNotNull(page.Result);
    }

    [TestMethod]
    public async Task A_run_can_be_stopped_and_says_so()
    {
        TaskCompletionSource<HuntResult> never = new();
        StubRunner runner = new() { Pending = never.Task };
        HuntPageViewModel page = new(runner, Clean);

        Task running = page.RunCommand.ExecuteAsync(null);
        Assert.AreEqual((true, AppTexts.HuntRunning.Format()), (page.IsRunning, page.StatusText));
        page.RunCancelCommand.Execute(null);
        await running;

        Assert.AreEqual(AppTexts.HuntStopped.Format(), page.ErrorText);
        Assert.AreEqual(AppTexts.HuntResultsNone.Format(), page.StatusText);
        Assert.IsFalse(page.IsRunning);
        Assert.IsNull(page.Result);
    }

    private sealed class StubRunner : IHuntRunner
    {
        public HuntResult Answer { get; init; } = new(["Name"], [["web01"], ["web02"]], TimeSpan.Zero);

        public string? Asked { get; private set; }

        public LdoException? Refusal { get; set; }

        public Task<HuntResult>? Pending { get; init; }

        public async Task<HuntResult> RunAsync(string query, CancellationToken cancellationToken)
        {
            Asked = query;
            if (Refusal is not null)
            {
                throw Refusal;
            }

            return Pending is null ? Answer : await Pending.WaitAsync(cancellationToken);
        }
    }
}
