using System.Text.Json.Nodes;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Detections;

[TestClass]
public sealed class DetectionFilesTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-export-{Guid.NewGuid():N}");

    public DetectionFilesTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [TestMethod]
    public void Each_rule_is_written_in_its_tactics_folder_and_a_file_there_already_is_kept_unless_forced()
    {
        IReadOnlyList<ExportedRule> exported = Exported();
        string export = Path.Join(folder, "rules");

        IReadOnlyList<WrittenRule> first = DetectionFiles.WriteAll(exported, export, force: false);
        IReadOnlyList<WrittenRule> again = DetectionFiles.WriteAll(exported, export, force: false);
        IReadOnlyList<WrittenRule> forced = DetectionFiles.WriteAll(exported, export, force: true);

        string written = Path.Join(export, "command-and-control", "beacon.yaml");
        Assert.AreEqual((WriteResult.Written, written), (first.Single().Result, first.Single().Target));
        Assert.AreEqual(exported[0].Text, File.ReadAllText(written));
        Assert.AreEqual(WriteResult.Kept, again.Single().Result);
        Assert.AreEqual(WriteResult.Written, forced.Single().Result);
        Assert.AreNotEqual(0xEF, File.ReadAllBytes(written)[0], "No byte order mark.");
    }

    [TestMethod]
    public void A_link_in_the_way_is_never_written_through()
    {
        string export = Path.Join(folder, "rules");
        string outside = Path.Join(folder, "outside");
        Directory.CreateDirectory(export);
        Directory.CreateDirectory(outside);
        string linkedFolder = Path.Join(export, "command-and-control");
        Directory.CreateSymbolicLink(linkedFolder, outside);

        WrittenRule throughFolder = DetectionFiles.WriteAll(Exported(), export, force: true).Single();

        Directory.Delete(linkedFolder);
        Directory.CreateDirectory(linkedFolder);
        string target = Path.Join(linkedFolder, "beacon.yaml");
        File.CreateSymbolicLink(target, Path.Join(outside, "elsewhere.yaml"));
        WrittenRule throughFile = DetectionFiles.WriteAll(Exported(), export, force: true).Single();

        Assert.AreEqual((WriteResult.Refused, WriteResult.Refused), (throughFolder.Result, throughFile.Result));
        Assert.IsEmpty(Directory.GetFiles(outside));
    }

    private static IReadOnlyList<ExportedRule> Exported()
    {
        JsonObject rule = new()
        {
            ["id"] = "1",
            ["displayName"] = "Beacon",
            ["detectionAction"] = new JsonObject { ["alertTemplate"] = new JsonObject { ["tactics"] = new JsonArray(new JsonObject { ["tactic"] = "CommandAndControl" }) } },
        };
        return DetectionExport.ExportAll([rule], keepId: true, Now, "tests");
    }
}
