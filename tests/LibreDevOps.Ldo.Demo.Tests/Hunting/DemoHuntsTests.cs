using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.Demo.Tests.Hunting;

[TestClass]
public sealed class DemoHuntsTests
{
    private static readonly DateTimeOffset Morning = new(2026, 12, 15, 9, 30, 0, TimeSpan.Zero);

    [TestMethod]
    public void The_answer_is_in_graphs_shape_with_typed_columns_and_cells()
    {
        JsonObject answer = DemoHunts.Answer(DemoTenant.SampleHunt, Morning);

        Assert.AreEqual("""{"name":"Logons","type":"Int64"}""", answer["schema"]![1]!.ToJsonString());
        Assert.AreEqual("""{"AccountName":"a.fraser","Logons":41,"Devices":3,"LastSeen":"2026-12-15T09:14:00Z"}""", answer["results"]![0]!.ToJsonString());
    }

    [TestMethod]
    public void Times_are_counted_back_from_when_it_is_asked()
    {
        JsonObject answer = DemoHunts.Answer("DeviceEvents | take 1", Morning.AddDays(3));

        Assert.AreEqual("""{"Timestamp":"2026-12-18T02:17:00Z","DeviceName":"LT-CON-0142","AccountName":"t.nakamura"}""", answer["results"]![0]!.ToJsonString());
    }

    [TestMethod]
    [DataRow("DeviceTvmSoftwareVulnerabilities | take 5", "DeviceName Missing", 3)]
    [DataRow("// first\nDeviceTvmSecureConfigurationAssessment\n| distinct DeviceName", "DeviceName", 0)]
    [DataRow("DeviceEvents | where Timestamp > ago(1d)", "Timestamp DeviceName AccountName", 1)]
    [DataRow("SomeOtherTable | take 1", "AccountName Logons Devices LastSeen", 4)]
    [DataRow("", "AccountName Logons Devices LastSeen", 4)]
    public void The_answer_goes_by_the_table_the_query_starts_with(string query, string columns, int rows)
    {
        JsonObject answer = DemoHunts.Answer(query, Morning);

        Assert.AreEqual(columns, string.Join(' ', answer["schema"]!.AsArray().Select(column => column!["name"]!.GetValue<string>())));
        Assert.HasCount(rows, answer["results"]!.AsArray());
    }

    [TestMethod]
    public void The_sample_query_passes_the_checks_and_asks_for_the_columns_the_answer_has()
    {
        Assert.IsEmpty(KqlLinter.Check(DemoTenant.SampleHunt));
        foreach (JsonNode? column in DemoHunts.Answer(DemoTenant.SampleHunt, Morning)["schema"]!.AsArray())
        {
            StringAssert.Contains(DemoTenant.SampleHunt, column!["name"]!.GetValue<string>(), StringComparison.Ordinal);
        }
    }
}
