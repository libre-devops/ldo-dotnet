using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.Demo.Tests.Hunting;

[TestClass]
public sealed class DemoHuntsTests
{
    private static readonly DateTimeOffset Morning = new(2026, 12, 15, 9, 30, 0, TimeSpan.Zero);

    [TestMethod]
    public void The_answer_is_in_graphs_shape_with_typed_columns_and_cells()
    {
        JsonObject answer = DemoHunts.Answer(DemoHuntRunner.SampleQuery, Morning);

        Assert.AreEqual("""{"name":"Logons","type":"Int64"}""", answer["schema"]![1]!.ToJsonString());
        Assert.AreEqual("""{"AccountName":"a.fraser","Logons":41,"Devices":3,"LastSeen":"2026-12-15T09:14:00Z"}""", answer["results"]![0]!.ToJsonString());
    }

    [TestMethod]
    public void Times_are_counted_back_from_when_it_is_asked()
    {
        HuntResult answer = DemoHunts.Result("DeviceEvents | take 1", Morning.AddDays(3));

        Assert.AreEqual("2026-12-18T02:17:00Z LT-CON-0142 t.nakamura", string.Join(' ', answer.Rows[0]));
    }

    [TestMethod]
    [DataRow("DeviceTvmSoftwareVulnerabilities | take 5")]
    [DataRow("DeviceTvmSecureConfigurationAssessment")]
    [DataRow("DeviceEvents")]
    [DataRow("SomeOtherTable")]
    public void The_table_holds_what_the_json_holds(string query)
    {
        JsonObject json = DemoHunts.Answer(query, Morning);
        HuntResult table = DemoHunts.Result(query, Morning);

        Assert.AreEqual(string.Join(' ', json["schema"]!.AsArray().Select(column => column!["name"]!.GetValue<string>())), string.Join(' ', table.Columns));
        Assert.HasCount(json["results"]!.AsArray().Count, table.Rows);
    }
}
