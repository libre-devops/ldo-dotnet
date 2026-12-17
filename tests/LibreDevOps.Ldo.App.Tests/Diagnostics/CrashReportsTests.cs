using LibreDevOps.Ldo.App.Diagnostics;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Diagnostics;

[TestClass]
public sealed class CrashReportsTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), "ldo-crashes-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void A_failure_on_the_window_is_written_down_and_the_app_carries_on()
    {
        CrashReports reports = new(folder, clock, "0.1.0");

        CrashRecord record = reports.Record(Thrown(new InvalidOperationException("The list changed.", new FormatException("Inside."))), CrashPlace.Window);

        Assert.IsTrue(record.CarryOn);
        Assert.AreEqual(Path.Join(folder, "crash-20261217-090000-000.txt"), record.File);
        Assert.Contains(record.File!, record.Note);
        string report = File.ReadAllText(record.File!);
        Assert.Contains("When: 2026-12-17T09:00:00.000Z", report);
        Assert.Contains("Where: the window's thread", report);
        Assert.Contains("Build: 0.1.0", report);
        Assert.Contains("System.InvalidOperationException: The list changed.", report);
        Assert.Contains("System.FormatException: Inside.", report);
        Assert.Contains(nameof(Thrown), report);
    }

    [TestMethod]
    public void A_storm_of_failures_stops_the_app_carrying_on_and_a_quiet_spell_lets_it_again()
    {
        CrashReports reports = new(folder, clock, "0.1.0");

        bool[] carried = [.. Enumerable.Range(0, CrashReports.Storm + 1).Select(_ => reports.Record(new InvalidOperationException("Again."), CrashPlace.Window).CarryOn)];
        clock.Advance(CrashReports.StormWindow);
        bool after = reports.Record(new InvalidOperationException("Later."), CrashPlace.Window).CarryOn;

        Assert.AreEqual("True True True False", string.Join(' ', carried));
        Assert.IsTrue(after);
        Assert.HasCount(CrashReports.Storm + 2, Directory.GetFiles(folder));
    }

    [TestMethod]
    public void The_process_closing_never_carries_on_and_one_failure_reaching_both_handlers_is_written_once()
    {
        CrashReports reports = new(folder, clock, "0.1.0");
        InvalidOperationException error = new("Fatal.");

        CrashRecord window = reports.Record(error, CrashPlace.Window);
        CrashRecord process = reports.Record(error, CrashPlace.Process);
        CrashRecord task = reports.Record(new InvalidOperationException("Background."), CrashPlace.Task);

        Assert.AreEqual((true, false, null, true), (window.CarryOn, process.CarryOn, process.File, task.CarryOn));
        Assert.HasCount(2, Directory.GetFiles(folder));
        Assert.Contains("Where: a task nothing waited for", File.ReadAllText(task.File!));
    }

    [TestMethod]
    public void Only_the_newest_reports_are_kept()
    {
        CrashReports reports = new(folder, clock, "0.1.0");

        for (int at = 0; at < CrashReports.Keep + 3; at++)
        {
            _ = reports.Record(new InvalidOperationException($"Number {at}."), CrashPlace.Task);
            clock.Advance(TimeSpan.FromMinutes(1));
        }

        string[] kept = [.. Directory.GetFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal)!];
        Assert.HasCount(CrashReports.Keep, kept);
        Assert.AreEqual("crash-20261217-090300-000.txt", kept[0]);
    }

    [TestMethod]
    public void Two_failures_in_the_same_moment_get_a_report_each()
    {
        CrashReports reports = new(folder, clock, "0.1.0");

        string? first = reports.Record(new InvalidOperationException("One."), CrashPlace.Task).File;
        string? second = reports.Record(new InvalidOperationException("Two."), CrashPlace.Task).File;

        Assert.AreEqual("crash-20261217-090000-000.txt crash-20261217-090000-000-2.txt", $"{Path.GetFileName(first)} {Path.GetFileName(second)}");
    }

    [TestMethod]
    public void With_nowhere_to_write_the_note_says_what_went_wrong_without_a_secret()
    {
        CrashReports reports = new(null, clock, "0.1.0");

        CrashRecord record = reports.Record(new InvalidOperationException("Refused with Bearer abcdefghijklmnop."), CrashPlace.Window);

        Assert.IsNull(record.File);
        Assert.EndsWith("Refused with Bearer [removed].", record.Note);
    }

    [TestMethod]
    public void A_folder_that_cannot_be_written_to_gives_no_report_and_no_failure()
    {
        File.WriteAllText(Path.Join(Path.GetTempPath(), Path.GetFileName(folder)), "a file, not a folder");
        try
        {
            CrashReports reports = new(Path.Join(Path.GetTempPath(), Path.GetFileName(folder)), clock, "0.1.0");

            Assert.IsNull(reports.Record(new InvalidOperationException("No room."), CrashPlace.Task).File);
        }
        finally
        {
            File.Delete(Path.Join(Path.GetTempPath(), Path.GetFileName(folder)));
        }
    }

    [TestMethod]
    [DataRow("Authorization: Bearer eyJhbGciOiJSUzI1NiJ9.eyJzdWIiOiIxIn0.c2lnbmF0dXJl failed", "Authorization: Bearer [token removed] failed")]
    [DataRow("token eyJhbGciOiJSUzI1NiJ9.eyJzdWIiOiIxIn0.c2lnbmF0dXJl in the body", "token [token removed] in the body")]
    [DataRow("Basic dXNlcjpwYXNzd29yZA== was refused", "Basic [removed] was refused")]
    [DataRow("grant_type=refresh_token&refresh_token=0.AAA-secret&client_secret=s3cr3t", "grant_type=refresh_token&refresh_token=[removed]&client_secret=[removed]")]
    [DataRow("{\"password\": \"hunter22\", \"user\": \"avery\"}", "{\"password\": \"[removed]\", \"user\": \"avery\"}")]
    [DataRow("The list changed while it was read.", "The list changed while it was read.")]
    [DataRow("Bearer abcdefghijklmnop. Then more.", "Bearer [removed]. Then more.")]
    public void Tokens_passwords_and_secrets_are_taken_out(string text, string clean) =>
        Assert.AreEqual(clean, CrashReports.Clean(text));

    [TestMethod]
    public void Nothing_to_record_is_a_mistake()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CrashReports(folder, clock, "0.1.0").Record(null!, CrashPlace.Window));
        Assert.ThrowsExactly<ArgumentNullException>(() => CrashReports.Describe(null!, CrashPlace.Window, clock.GetUtcNow(), "0.1.0"));
        Assert.ThrowsExactly<ArgumentNullException>(() => CrashReports.Clean(null!));
        Assert.Contains("Where: 9", CrashReports.Describe(new InvalidOperationException("x"), (CrashPlace)9, clock.GetUtcNow(), "0.1.0"));
    }

    private static InvalidOperationException Thrown(InvalidOperationException error)
    {
        try
        {
            throw error;
        }
        catch (InvalidOperationException caught)
        {
            return caught;
        }
    }
}
