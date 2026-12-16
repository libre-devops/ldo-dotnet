using System.Text.Json.Nodes;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Detections;

[TestClass]
public sealed class DetectionExportTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);
    private static readonly JsonArray Cases = (JsonArray)JsonNode.Parse(Read("export-cases.json"))!;

    public static IEnumerable<object[]> Named => Cases.Select(item => new object[] { (string)item!["name"]! });

    [TestMethod]
    [DynamicData(nameof(Named))]
    public void It_exports_what_ldo_cli_exports(string name)
    {
        JsonNode found = Cases.Single(item => (string)item!["name"]! == name)!;
        IEnumerable<JsonObject> rules = found["input"]!.AsArray().Select(rule => (JsonObject)rule!.DeepClone());

        IReadOnlyList<ExportedRule> exported = DetectionExport.ExportAll(rules, (bool)found["keep_id"]!, Now, "ldo-dotnet tests");

        JsonArray expected = found["output"]!.AsArray();
        Assert.HasCount(expected.Count, exported);
        for (int at = 0; at < expected.Count; at++)
        {
            Assert.AreEqual((string)expected[at]!["path"]!, exported[at].Path);
            Assert.AreEqual((string)expected[at]!["text"]!, exported[at].Text);
            Assert.AreEqual(string.Join('|', expected[at]!["notes"]!.AsArray().Select(note => (string)note!)), string.Join('|', exported[at].Notes));
        }
    }

    [TestMethod]
    public void A_rule_reads_the_current_shape_and_the_legacy_one()
    {
        JsonObject current = (JsonObject)Cases.Single(item => (string)item!["name"]! == "current")!["input"]![0]!.DeepClone();
        JsonObject legacy = (JsonObject)Cases.Single(item => (string)item!["name"]! == "legacy")!["input"]![0]!.DeepClone();

        DetectionRule rule = DetectionRule.Read(current);
        DetectionRule old = DetectionRule.Read(legacy);

        Assert.AreEqual(("7506", "enabled", "every 3h", "Certutil download", "medium"), (rule.Id, rule.Status, rule.Schedule, rule.Title, rule.Severity));
        Assert.AreEqual(("CommandAndControl", "T1105 T1059 T1059.001"), (string.Join(' ', rule.Tactics), string.Join(' ', rule.Techniques)));
        Assert.AreEqual(new DateTimeOffset(2026, 9, 25, 12, 0, 0, TimeSpan.Zero), rule.NextRun);
        Assert.AreEqual(("ana@example.com", new DateTimeOffset(2026, 9, 20, 9, 0, 0, TimeSpan.Zero)), (rule.ModifiedBy, rule.Modified));
        Assert.StartsWith("DeviceProcessEvents\n", rule.Query);
        Assert.IsFalse(rule.AutoDisabled);
        Assert.AreEqual(("disabled", "PT12H", "every 12h", "Execution", "T1059"), (old.Status, old.Frequency, old.Schedule, string.Join(' ', old.Tactics), string.Join(' ', old.Techniques)));
        Assert.IsNull(old.NextRun);
    }

    [TestMethod]
    public void A_rule_with_nothing_known_is_still_read()
    {
        DetectionRule rule = DetectionRule.Read(new JsonObject { ["status"] = "autoDisabled", ["schedule"] = new JsonObject { ["frequency"] = "PT6H" }, ["isEnabled"] = 3 });
        DetectionRule bare = DetectionRule.Read([]);

        Assert.AreEqual((true, "PT6H"), (rule.AutoDisabled, rule.Schedule));
        Assert.AreEqual((string.Empty, "-", string.Empty), (bare.Status, bare.Schedule, bare.Query));
        Assert.AreEqual("True", DetectionRule.Read(new JsonObject { ["id"] = true }).Id);
        Assert.AreEqual("12", DetectionRule.Read(new JsonObject { ["id"] = 12 }).Id);
    }

    private static string Read(string name)
    {
        using Stream stream = typeof(DetectionExportTests).Assembly.GetManifestResourceStream(name)!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }
}
