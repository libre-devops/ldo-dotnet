using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class ShiftStartFileTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-shift-{Guid.NewGuid():N}");

    private string File => Path.Join(folder, "local", "shift-start.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void Off_until_kept_then_read_back_and_the_folder_is_made_for_it()
    {
        Assert.AreEqual(ShiftStart.Off, ShiftStartFile.Read(File));
        ShiftStart shift = new("runs/daily", new TimeOnly(7, 30), new DateOnly(2026, 12, 17));

        Assert.IsTrue(ShiftStartFile.Keep(File, shift));

        Assert.AreEqual(shift, ShiftStartFile.Read(File));
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
        string written = System.IO.File.ReadAllText(File).ReplaceLineEndings("\n");
        Assert.AreEqual("{\n  \"version\": 1,\n  \"runbook\": \"runs/daily\",\n  \"at\": \"07:30\",\n  \"done\": \"2026-12-17\"\n}", written);
    }

    [TestMethod]
    public void Off_is_kept_with_its_time_and_no_runbook()
    {
        Assert.IsTrue(ShiftStartFile.Keep(File, ShiftStart.Off with { At = new TimeOnly(9, 0) }));

        Assert.AreEqual(new ShiftStart(null, new TimeOnly(9, 0)), ShiftStartFile.Read(File));
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("[\"runs/daily\"]")]
    [DataRow("""{"runbook":"runs/daily"}""")]
    [DataRow("""{"runbook":"runs/daily","at":"8 o'clock"}""")]
    [DataRow("""{"runbook":"runs/daily","at":8}""")]
    public void A_file_not_understood_is_no_shift_start(string text)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, text);

        Assert.AreEqual(ShiftStart.Off, ShiftStartFile.Read(File));
    }

    [TestMethod]
    public void A_day_or_a_runbook_not_understood_is_left_out()
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, """{"runbook":"","at":"08:00","done":"yesterday"}""");

        Assert.AreEqual(new ShiftStart(null, new TimeOnly(8, 0)), ShiftStartFile.Read(File));
    }

    [TestMethod]
    public void A_file_that_cannot_be_written_is_not_kept()
    {
        // A folder where the file should be: neither the move nor the write can put a file there.
        _ = Directory.CreateDirectory(File);

        Assert.IsFalse(ShiftStartFile.Keep(File, ShiftStart.Off));
        Assert.AreEqual(ShiftStart.Off, ShiftStartFile.Read(File));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => ShiftStartFile.Keep(File, null!));
    }
}
