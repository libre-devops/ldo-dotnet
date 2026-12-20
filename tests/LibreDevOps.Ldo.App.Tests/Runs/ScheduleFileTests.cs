using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class ScheduleFileTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-schedules-{Guid.NewGuid():N}");

    private string File => Path.Join(folder, "local", "schedules.json");

    private string ShiftStart => Path.Join(folder, "local", "shift-start.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void None_until_kept_then_read_back_and_the_folder_is_made_for_them()
    {
        Assert.IsEmpty(ScheduleFile.Read(File));
        Schedule[] schedules =
        [
            new("windows-11-daily-checks", new TimeOnly(7, 30), ScheduleDays.Weekdays, new DateOnly(2026, 12, 17)),
            new("friday-handover", new TimeOnly(16, 0), ScheduleDays.Friday | ScheduleDays.Sunday, Starts: new DateOnly(2026, 12, 18)),
        ];

        Assert.IsTrue(ScheduleFile.Keep(File, schedules));

        CollectionAssert.AreEqual(schedules, ScheduleFile.Read(File).ToArray());
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
        string written = System.IO.File.ReadAllText(File).ReplaceLineEndings("\n");
        Assert.AreEqual(
            """
            {
              "version": 1,
              "schedules": [
                {
                  "runbook": "windows-11-daily-checks",
                  "at": "07:30",
                  "days": [
                    "mon",
                    "tue",
                    "wed",
                    "thu",
                    "fri"
                  ],
                  "done": "2026-12-17"
                },
                {
                  "runbook": "friday-handover",
                  "at": "16:00",
                  "days": [
                    "fri",
                    "sun"
                  ],
                  "starts": "2026-12-18"
                }
              ]
            }
            """.ReplaceLineEndings("\n"),
            written);
    }

    [TestMethod]
    public void No_schedules_are_kept_as_an_empty_list()
    {
        Assert.IsTrue(ScheduleFile.Keep(File, []));

        Assert.IsEmpty(ScheduleFile.Read(File, ShiftStart));
        StringAssert.Contains(System.IO.File.ReadAllText(File), "\"schedules\": []", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("[\"daily\"]")]
    [DataRow("""{"version":1}""")]
    [DataRow("""{"version":1,"schedules":{"runbook":"daily"}}""")]
    public void A_file_not_understood_is_no_schedules(string text)
    {
        Write(File, text);

        Assert.IsEmpty(ScheduleFile.Read(File));
    }

    [TestMethod]
    public void An_entry_not_understood_is_left_out_and_the_rest_are_read()
    {
        Write(File, """
            {"version":1,"schedules":[
              "daily",
              {"at":"08:00","days":["mon"]},
              {"runbook":"","at":"08:00","days":["mon"]},
              {"runbook":"daily","at":"8 o'clock","days":["mon"]},
              {"runbook":"daily","at":"08:00"},
              {"runbook":"daily","at":"08:00","days":["someday",3]},
              {"runbook":"daily","at":"09:00","days":["sat","someday"],"done":"yesterday","starts":7}
            ]}
            """);

        Assert.AreEqual(new Schedule("daily", new TimeOnly(9, 0), ScheduleDays.Saturday), ScheduleFile.Read(File).Single());
    }

    [TestMethod]
    public void The_earlier_shift_start_is_read_as_one_schedule_every_day_with_the_day_it_was_done()
    {
        Write(ShiftStart, """{"version":1,"runbook":"runs/windows-11-daily-checks","at":"07:30","done":"2026-12-17"}""");

        IReadOnlyList<Schedule> read = ScheduleFile.Read(File, ShiftStart);

        Assert.AreEqual(new Schedule("windows-11-daily-checks", new TimeOnly(7, 30), ScheduleDays.EveryDay, new DateOnly(2026, 12, 17)), read.Single());
        Assert.IsFalse(System.IO.File.Exists(File), "Reading writes nothing.");
    }

    [TestMethod]
    public void The_earlier_shift_start_is_read_only_until_the_schedules_are_kept_and_is_never_changed()
    {
        string earlier = """{"version":1,"runbook":"runs/windows-11-daily-checks","at":"07:30"}""";
        Write(ShiftStart, earlier);

        Assert.IsTrue(ScheduleFile.Keep(File, []));

        Assert.IsEmpty(ScheduleFile.Read(File, ShiftStart));
        Assert.AreEqual(earlier, System.IO.File.ReadAllText(ShiftStart));
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("""{"version":1,"at":"08:00"}""")]
    [DataRow("""{"version":1,"runbook":"runs/","at":"08:00"}""")]
    [DataRow("""{"version":1,"runbook":"runs/daily","at":"8 o'clock"}""")]
    [DataRow("""{"version":1,"runbook":"runs/daily"}""")]
    public void An_earlier_shift_start_that_was_off_or_is_not_understood_is_no_schedule(string text)
    {
        Write(ShiftStart, text);

        Assert.IsEmpty(ScheduleFile.Read(File, ShiftStart));
    }

    [TestMethod]
    public void An_earlier_shift_start_without_the_pages_prefix_keeps_its_id()
    {
        Write(ShiftStart, """{"runbook":"daily","at":"06:00","done":"never"}""");

        Assert.AreEqual(new Schedule("daily", new TimeOnly(6, 0), ScheduleDays.EveryDay), ScheduleFile.Read(File, ShiftStart).Single());
    }

    [TestMethod]
    public void No_earlier_shift_start_is_no_schedules() =>
        Assert.IsEmpty(ScheduleFile.Read(File, ShiftStart));

    [TestMethod]
    public void A_file_that_cannot_be_written_is_not_kept()
    {
        // A folder where the file should be: neither the move nor the write can put a file there.
        _ = Directory.CreateDirectory(File);

        Assert.IsFalse(ScheduleFile.Keep(File, [new Schedule("daily", new TimeOnly(8, 0), ScheduleDays.Monday)]));
        Assert.IsEmpty(ScheduleFile.Read(File));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => ScheduleFile.Keep(File, null!));
    }

    private static void Write(string path, string text)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, text);
    }
}
