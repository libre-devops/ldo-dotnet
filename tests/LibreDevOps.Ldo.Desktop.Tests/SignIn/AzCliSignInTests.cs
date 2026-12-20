using System.Diagnostics;
using System.IO;
using LibreDevOps.Ldo.Desktop.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests.SignIn;

// The real az is never run: a made-up az.cmd stands in for it, in a folder named as awkwardly as
// "Program Files (x86)", so what is checked is the way a program is started and ended.
[TestClass]
public sealed class AzCliSignInTests : IDisposable
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private const string Graph = "https://graph.microsoft.com/.default";
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private readonly FakeTimeProvider clock = new();
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo az (x86) {Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void It_asks_az_to_sign_in_to_the_tenant_and_nothing_else()
    {
        Assert.AreEqual($"login --tenant {Tenant} --allow-no-subscriptions --only-show-errors --output none", AzCliSignIn.Arguments(Tenant, null));
        Assert.AreEqual($"login --tenant {Tenant} --allow-no-subscriptions --only-show-errors --output none --scope {Graph}", AzCliSignIn.Arguments(Tenant, Graph));
        Assert.EndsWith("--scope https://management.core.windows.net//.default", AzCliSignIn.Arguments(Tenant, "https://management.core.windows.net//.default"));
    }

    [TestMethod]
    [DataRow("contoso")]
    [DataRow("11111111-2222-3333-4444-555555555555 & calc")]
    [DataRow("{11111111-2222-3333-4444-555555555555}")]
    [DataRow("")]
    public async Task A_tenant_id_that_is_not_a_guid_never_reaches_a_command_line(string tenant)
    {
        bool looked = false;
        using AzCliSignIn signIn = new(clock, () =>
        {
            looked = true;
            return null;
        });

        _ = Assert.ThrowsExactly<ArgumentException>(() => AzCliSignIn.Arguments(tenant, null));
        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() => signIn.RunAsync(tenant, null, Limit, CancellationToken.None));

        Assert.IsFalse(looked);
    }

    [TestMethod]
    [DataRow("https://graph.microsoft.com/.default & calc")]
    [DataRow("https://graph.microsoft.com/.default\" & calc")]
    [DataRow("http://graph.microsoft.com/.default")]
    [DataRow("https://graph.microsoft.com/User.Read")]
    [DataRow("https://%TEMP%/.default")]
    [DataRow("graph")]
    public void A_scope_that_is_not_a_services_own_never_reaches_a_command_line(string scope) =>
        _ = Assert.ThrowsExactly<ArgumentException>(() => AzCliSignIn.Arguments(Tenant, scope));

    [TestMethod]
    public void It_starts_az_through_cmd_from_System32_with_no_window_and_three_settings_of_its_own()
    {
        const string Az = @"C:\Program Files (x86)\Microsoft SDKs\Azure\CLI2\wbin\az.cmd";

        ProcessStartInfo start = AzCliSignIn.StartInfo(Az, "login --tenant x");

        Assert.AreEqual(Path.Join(Environment.SystemDirectory, "cmd.exe"), start.FileName);
        Assert.AreEqual($"/d /s /c \"\"{Az}\" login --tenant x\"", start.Arguments);
        Assert.AreEqual(Environment.SystemDirectory, start.WorkingDirectory);
        Assert.AreEqual((false, true, true, true, true), (start.UseShellExecute, start.CreateNoWindow, start.RedirectStandardInput, start.RedirectStandardOutput, start.RedirectStandardError));
        Assert.AreEqual("false", start.Environment["AZURE_CORE_ENABLE_BROKER_ON_WINDOWS"]);
        Assert.AreEqual("off", start.Environment["AZURE_CORE_LOGIN_EXPERIENCE_V2"]);
        Assert.AreEqual("true", start.Environment["AZURE_CORE_NO_COLOR"]);
    }

    [TestMethod]
    public void It_finds_az_in_the_first_folder_of_the_path_that_has_it_by_the_names_cmd_tries()
    {
        HashSet<string> files = new(StringComparer.OrdinalIgnoreCase) { @"C:\b\az.exe", @"C:\b\az.cmd", @"C:\c\az.cmd", @"C:\d\az.bat", @"C:\d\az.cmd" };

        // In one folder cmd takes .exe before .bat before .cmd, as PATHEXT lists them.
        Assert.AreEqual(@"C:\b\az.exe", AzCliSignIn.Find(@"C:\a;C:\b;C:\c", files.Contains));
        Assert.AreEqual(@"C:\d\az.bat", AzCliSignIn.Find(@"C:\d;C:\b", files.Contains));
        Assert.AreEqual(@"C:\c\az.cmd", AzCliSignIn.Find(@" C:\a ;; C:\c ", files.Contains));
        Assert.IsNull(AzCliSignIn.Find(@"C:\a;C:\e", files.Contains));
        Assert.IsNull(AzCliSignIn.Find(null, files.Contains));
        Assert.IsNull(AzCliSignIn.Find(string.Empty, files.Contains));
    }

    // cmd reads a %NAME% even inside quotes (and a !NAME! where that is turned on), and a folder
    // that is not a full path depends on where the app was started: az is never run from any of them.
    [TestMethod]
    public void It_never_runs_az_from_a_folder_cmd_would_read_as_more_than_a_name()
    {
        static bool Anywhere(string file) => file.EndsWith("az.cmd", StringComparison.Ordinal);

        Assert.IsNull(AzCliSignIn.Find(@"C:\%TEMP%\bin;C:\!TEMP!\bin;C:\a""b;tools;.;..\bin", Anywhere));
        Assert.AreEqual(@"C:\safe\az.cmd", AzCliSignIn.Find(@"C:\%TEMP%\bin;C:\safe", Anywhere));
    }

    [TestMethod]
    public async Task With_no_az_it_says_so_and_starts_nothing()
    {
        using AzCliSignIn signIn = new(clock, () => null);

        CliSignInResult result = await signIn.RunAsync(Tenant, null, Limit, CancellationToken.None);

        Assert.AreEqual(new CliSignInResult(CliSignInEnd.NotInstalled, 0, string.Empty), result);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task An_az_that_ends_well_is_a_sign_in_and_it_was_given_what_was_asked_from_System32()
    {
        using AzCliSignIn signIn = new(clock, () => Az(
            "echo args=%* 1>&2",
            "echo broker=%AZURE_CORE_ENABLE_BROKER_ON_WINDOWS% picker=%AZURE_CORE_LOGIN_EXPERIENCE_V2% colour=%AZURE_CORE_NO_COLOR% 1>&2",
            "echo cwd=%CD% 1>&2",
            "echo this goes nowhere",
            "exit /b 0"));

        CliSignInResult result = await signIn.RunAsync(Tenant, Graph, Limit, TestContext.CancellationToken);

        Assert.AreEqual((CliSignInEnd.SignedIn, 0), (result.End, result.ExitCode));
        Assert.Contains($"args=login --tenant {Tenant} --allow-no-subscriptions --only-show-errors --output none --scope {Graph}", result.Said);
        Assert.Contains("broker=false picker=off colour=true", result.Said);
        Assert.Contains($"cwd={Environment.SystemDirectory}", result.Said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("this goes nowhere", result.Said, StringComparison.Ordinal);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task An_az_that_ends_badly_is_a_failure_with_its_exit_code_and_the_last_of_what_it_said()
    {
        using AzCliSignIn signIn = new(clock, () => Az(
            "for /l %%i in (1,1,400) do echo padding padding padding padding padding padding 1>&2",
            "echo ERROR: AADSTS50076: made up 1>&2",
            "exit /b 3"));

        CliSignInResult result = await signIn.RunAsync(Tenant, null, Limit, TestContext.CancellationToken);

        Assert.AreEqual((CliSignInEnd.Failed, 3), (result.End, result.ExitCode));
        Assert.Contains("AADSTS50076", result.Said);
        Assert.IsLessThanOrEqualTo(8_000, result.Said.Length);
    }

    // The made-up az starts a program of its own that outlives it (as az starts Python). The fake
    // clock never ends the wait for what az wrote, so the run comes back only once every program
    // holding az's output is gone: the whole tree, not cmd alone.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task A_sign_in_not_finished_in_time_ends_az_and_all_it_started()
    {
        using AzCliSignIn signIn = new(clock, () => Az("ping -n 40 127.0.0.1 >nul", "exit /b 0"));

        Task<CliSignInResult> running = signIn.RunAsync(Tenant, null, Limit, TestContext.CancellationToken);
        clock.Advance(Limit);
        CliSignInResult result = await running;

        Assert.AreEqual(new CliSignInResult(CliSignInEnd.TimedOut, 0, string.Empty), result);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task A_person_who_gives_up_ends_az_and_all_it_started()
    {
        using AzCliSignIn signIn = new(clock, () => Az("ping -n 40 127.0.0.1 >nul", "exit /b 0"));
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);

        Task<CliSignInResult> running = signIn.RunAsync(Tenant, null, Limit, stop.Token);
        await stop.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => running);
    }

    // Closing the app while the browser is still open: the az is ended there and then, and a
    // sign-in asked for afterwards starts nothing.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Closing_the_app_ends_an_az_still_waiting_and_starts_no_more()
    {
        string started = Path.Join(folder, "started.txt");
        using AzCliSignIn signIn = new(clock, () => Az($"echo started > \"{started}\"", "ping -n 40 127.0.0.1 >nul", "exit /b 0"));

        Task<CliSignInResult> running = signIn.RunAsync(Tenant, null, Limit, TestContext.CancellationToken);
        while (!File.Exists(started))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), TimeProvider.System, TestContext.CancellationToken);
        }

        signIn.Dispose();
        CliSignInResult result = await running;

        // Ended, not left to finish: an az that ran to its end would have signed in.
        Assert.AreEqual(CliSignInEnd.Failed, result.End);
        Assert.AreNotEqual(0, result.ExitCode);

        File.Delete(started);
        CliSignInResult after = await signIn.RunAsync(Tenant, null, Limit, TestContext.CancellationToken);
        Assert.AreEqual(CliSignInEnd.NotInstalled, after.End);
        Assert.IsFalse(File.Exists(started));
    }

    public TestContext TestContext { get; set; } = null!;

    private string Az(params string[] lines)
    {
        _ = Directory.CreateDirectory(folder);
        string path = Path.Join(folder, "az.cmd");
        File.WriteAllLines(path, ["@echo off", .. lines]);
        return path;
    }
}
