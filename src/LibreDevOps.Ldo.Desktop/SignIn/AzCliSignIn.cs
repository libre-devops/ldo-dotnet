using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.Desktop.SignIn;

/// <summary>
/// Runs the Azure CLI's own sign-in when the person asks for it: <c>az login --tenant</c>, with no
/// console window, which opens Microsoft's sign-in page in their browser. The app never sees what
/// is typed there and reads no token: az keeps its sign-in where it always does, and the app asks
/// az for tokens afterwards as before.
/// </summary>
/// <remarks>
/// <para>
/// What is run is fixed but for the tenant's id and the scope, and both are checked before they go
/// near a command line. az is looked for on the PATH and run through cmd.exe from System32, as
/// Azure.Identity runs it for a token: cmd looks in its working folder before the PATH, so that
/// folder is System32 and never the app's own.
/// </para>
/// <para>
/// Three of az's settings are set for this one run, through its environment, and az's own
/// configuration is left as it is: the sign-in is in the browser (the Windows account picker az
/// uses by default wants a console window to sit over, and this run has none), nothing is asked on
/// the console afterwards (which subscription to use), and its output has no colour codes.
/// </para>
/// <para>
/// An az still waiting for the browser is ended when the person gives up, when the limit passes,
/// and when this is disposed of as the app closes: a sign-in is never left running unseen.
/// </para>
/// </remarks>
/// <param name="clock">Tells the time, for the limit.</param>
/// <param name="find">Gives the full path of az, or null when there is none; null to look on the PATH.</param>
internal sealed partial class AzCliSignIn(TimeProvider clock, Func<string?>? find = null) : ICliSignIn, IDisposable
{
    // The most of what az wrote that is kept: enough to hold Entra ID's code.
    private const int Kept = 8_000;

    // How long what az wrote is waited for once az has ended.
    private static readonly TimeSpan ReadOut = TimeSpan.FromSeconds(2);

    // The names az goes by on Windows, in the order cmd tries them in a folder (PATHEXT's own),
    // so the az signed in is the az Azure.Identity later asks for tokens.
    private static readonly string[] Names = ["az.exe", "az.bat", "az.cmd"];

    // The runs of az under way, so that closing the app ends them.
    private readonly HashSet<Process> running = [];
    private bool closed;

    /// <inheritdoc />
    /// <exception cref="ArgumentException">The tenant's id is not a GUID, or the scope is not one of a service's own.</exception>
    public async Task<CliSignInResult> RunAsync(string tenantId, string? scope, TimeSpan limit, CancellationToken cancellationToken)
    {
        // The limit starts before anything is awaited, so a test's clock can pass it at once.
        using CancellationTokenSource timer = new(limit, clock);
        string arguments = Arguments(tenantId, scope);
        if ((find ?? OnPath)() is not { } az)
        {
            return new CliSignInResult(CliSignInEnd.NotInstalled, 0, string.Empty);
        }

        using Process process = new() { StartInfo = StartInfo(az, arguments) };
        if (!Start(process))
        {
            return new CliSignInResult(CliSignInEnd.NotInstalled, 0, string.Empty);
        }

        try
        {
            // Nothing is ever typed into it: with no input, az has nothing to wait for but the browser.
            process.StandardInput.Close();
            StringBuilder said = new();
            Task reading = Task.WhenAll(ReadAsync(process.StandardError, said), ReadAsync(process.StandardOutput, null));
            using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(timer.Token, cancellationToken);
            try
            {
                await process.WaitForExitAsync(either.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                End(process);
                await ReadOutAsync(reading).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                return new CliSignInResult(CliSignInEnd.TimedOut, 0, string.Empty);
            }

            await ReadOutAsync(reading).ConfigureAwait(false);
            int code = process.ExitCode;
            lock (said)
            {
                return new CliSignInResult(code == 0 ? CliSignInEnd.SignedIn : CliSignInEnd.Failed, code, said.ToString());
            }
        }
        finally
        {
            lock (running)
            {
                _ = running.Remove(process);
            }
        }
    }

    /// <summary>Ends every az still waiting for the person, and starts no more.</summary>
    public void Dispose()
    {
        Process[] left;
        lock (running)
        {
            closed = true;
            left = [.. running];
        }

        foreach (Process process in left)
        {
            End(process);
        }
    }

    /// <summary>What az is asked to do, as cmd takes it after the program's own path.</summary>
    /// <param name="tenantId">The tenant's id.</param>
    /// <param name="scope">The one resource the sign-in is for, or null for az's own.</param>
    /// <returns>The arguments.</returns>
    /// <exception cref="ArgumentException">The tenant's id is not a GUID, or the scope is not one of a service's own.</exception>
    internal static string Arguments(string tenantId, string? scope)
    {
        if (!Guid.TryParseExact(tenantId, "D", out Guid tenant))
        {
            throw new ArgumentException("A tenant's id is a GUID.", nameof(tenantId));
        }

        if (scope is not null && !ScopeShape().IsMatch(scope))
        {
            throw new ArgumentException("A scope is a service's https address followed by /.default.", nameof(scope));
        }

        // A tenant with no subscription is one a security team signs in to all the time.
        string asked = $"login --tenant {tenant:D} --allow-no-subscriptions --only-show-errors --output none";
        return scope is null ? asked : $"{asked} --scope {scope}";
    }

    /// <summary>How az is started: through cmd.exe, from System32, with no window and nothing of the app's console.</summary>
    /// <param name="az">The full path of az.</param>
    /// <param name="arguments">What it is asked to do.</param>
    /// <returns>The start.</returns>
    internal static ProcessStartInfo StartInfo(string az, string arguments)
    {
        ProcessStartInfo start = new(Path.Join(Environment.SystemDirectory, "cmd.exe"))
        {
            // /d: none of cmd's AutoRun commands. /s with one pair of quotes round the whole line:
            // cmd takes the outer pair off and leaves the pair round az's path, whatever the path
            // holds (a "Program Files (x86)" would otherwise lose its quotes).
            Arguments = $"/d /s /c \"\"{az}\" {arguments}\"",
            WorkingDirectory = Environment.SystemDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["AZURE_CORE_ENABLE_BROKER_ON_WINDOWS"] = "false";
        start.Environment["AZURE_CORE_LOGIN_EXPERIENCE_V2"] = "off";
        start.Environment["AZURE_CORE_NO_COLOR"] = "true";
        return start;
    }

    /// <summary>Finds az in the folders of a PATH, as cmd would, leaving out any folder cmd would read as more than a name.</summary>
    /// <param name="path">The PATH, or null when there is none.</param>
    /// <param name="exists">Says whether a file is there.</param>
    /// <returns>Its full path, or null when it is in none of them.</returns>
    internal static string? Find(string? path, Func<string, bool> exists)
    {
        foreach (string folder in (path ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // A folder is never run from when its name holds a character cmd gives a meaning to
            // inside quotes (a variable of either kind, or the quote itself), or is not a full path.
            if (folder.AsSpan().ContainsAny('%', '!', '"') || !Path.IsPathFullyQualified(folder))
            {
                continue;
            }

            foreach (string name in Names)
            {
                string candidate = Path.Join(folder, name);
                if (exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private static string? OnPath() => Find(Environment.GetEnvironmentVariable("PATH"), File.Exists);

    // Starts az and keeps it among the runs under way. False when it could not be started, or the
    // app is closing: nothing is started then.
    private bool Start(Process process)
    {
        lock (running)
        {
            if (closed)
            {
                return false;
            }

            try
            {
                _ = process.Start();
            }
            catch (Win32Exception)
            {
                return false;
            }

            _ = running.Add(process);
            return true;
        }
    }

    // Reads what az writes as it writes it, keeping the last of its errors and none of the rest.
    // A pipe that is never drained would stop az once it filled.
    private static async Task ReadAsync(StreamReader from, StringBuilder? kept)
    {
        char[] block = new char[1024];
        try
        {
            int read;
            while ((read = await from.ReadAsync(block.AsMemory(), CancellationToken.None).ConfigureAwait(false)) > 0)
            {
                if (kept is null)
                {
                    continue;
                }

                lock (kept)
                {
                    _ = kept.Append(block, 0, read);
                    if (kept.Length > Kept)
                    {
                        _ = kept.Remove(0, kept.Length - Kept);
                    }
                }
            }
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The pipe went with the process: what was read is what there is.
        }
    }

    // Once az has ended, what it wrote is there within a moment. It is not waited for without end:
    // a browser az started can hold the pipe open for as long as the browser runs.
    private async Task ReadOutAsync(Task reading) =>
        _ = await Task.WhenAny(reading, Task.Delay(ReadOut, clock)).ConfigureAwait(false);

    // az and whatever it started are ended. A browser az opened is not one of them when a browser
    // was already running (the new one hands the page over and ends by itself).
    private static void End(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It ended by itself in the meantime, or its run has finished and let go of it.
        }
        catch (Win32Exception)
        {
            // It is ending already, or is no longer ours to end.
        }
    }

    [GeneratedRegex(@"\Ahttps://[A-Za-z0-9.\-]+(/[A-Za-z0-9.\-_]+)*/{1,2}\.default\z")]
    private static partial Regex ScopeShape();
}
