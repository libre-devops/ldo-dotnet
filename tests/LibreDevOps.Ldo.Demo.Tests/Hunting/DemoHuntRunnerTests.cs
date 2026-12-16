using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Hunting;

[TestClass]
public sealed class DemoHuntRunnerTests
{
    [TestMethod]
    public async Task Every_row_of_the_answer_has_a_value_for_each_column()
    {
        HuntResult answer = await new DemoHuntRunner().RunAsync(DemoHuntRunner.SampleQuery, CancellationToken.None);

        Assert.IsNotEmpty(answer.Rows);
        foreach (IReadOnlyList<string> row in answer.Rows)
        {
            Assert.HasCount(answer.Columns.Count, row);
        }
    }

    [TestMethod]
    [DataRow("DeviceTvmSoftwareVulnerabilities | take 5", "DeviceName Missing", 3)]
    [DataRow("// first\nDeviceTvmSecureConfigurationAssessment\n| distinct DeviceName", "DeviceName", 0)]
    [DataRow("DeviceEvents | where Timestamp > ago(1d)", "Timestamp DeviceName AccountName", 1)]
    [DataRow("SomeOtherTable | take 1", "AccountName Logons Devices LastSeen", 4)]
    [DataRow("", "AccountName Logons Devices LastSeen", 4)]
    public async Task The_answer_goes_by_the_table_the_query_starts_with(string query, string columns, int rows)
    {
        HuntResult answer = await new DemoHuntRunner().RunAsync(query, CancellationToken.None);

        Assert.AreEqual(columns, string.Join(' ', answer.Columns));
        Assert.HasCount(rows, answer.Rows);
    }

    [TestMethod]
    public async Task It_waits_as_long_as_it_was_told_to_before_it_answers()
    {
        FakeTimeProvider clock = new();
        Task<HuntResult> answer = new DemoHuntRunner(clock, TimeSpan.FromSeconds(2)).RunAsync(DemoHuntRunner.SampleQuery, CancellationToken.None);

        clock.Advance(TimeSpan.FromSeconds(1.9));
        Assert.IsFalse(answer.IsCompleted);

        clock.Advance(TimeSpan.FromSeconds(0.1));
        Assert.IsNotEmpty((await answer).Rows);
    }

    [TestMethod]
    public void The_sample_query_passes_the_checks() => Assert.IsEmpty(KqlLinter.Check(DemoHuntRunner.SampleQuery));

    [TestMethod]
    public async Task The_sample_query_asks_for_the_columns_the_answer_has()
    {
        HuntResult answer = await new DemoHuntRunner().RunAsync(DemoHuntRunner.SampleQuery, CancellationToken.None);

        foreach (string column in answer.Columns)
        {
            StringAssert.Contains(DemoHuntRunner.SampleQuery, column, StringComparison.Ordinal);
        }
    }
}
