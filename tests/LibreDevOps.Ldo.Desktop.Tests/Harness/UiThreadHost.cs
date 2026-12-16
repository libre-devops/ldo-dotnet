using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests.Harness;

/// <summary>
/// One thread for every WPF test: a process may hold one application, and what it makes belongs to
/// the thread that made it. Nothing here shows a window.
/// </summary>
internal static class UiThreadHost
{
    private static readonly Lazy<Dispatcher> Owner = new(Start, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Runs a test's body on the WPF thread. What it throws is thrown again to the test.</summary>
    public static void Run(Action action) => Owner.Value.Invoke(action);

    /// <summary>
    /// Lets everything waiting for the WPF thread have its turn: what a view model posted back to
    /// it, bindings, layout. Call it from inside <see cref="Run" />.
    /// </summary>
    public static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>Moves a fake clock on, then lets the page catch up. Call it from inside <see cref="Run" />.</summary>
    /// <remarks>
    /// The engine does not come back to the thread it was called on, and .NET will not run such
    /// code in line on a thread that has a synchronisation context: it hands it to the thread
    /// pool, where it would race the next move of the clock. So the context is put aside while
    /// the clock moves, and everything the move sets off happens before it returns.
    /// </remarks>
    public static void Advance(FakeTimeProvider clock, TimeSpan by)
    {
        SynchronizationContext? home = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            clock.Advance(by);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(home);
        }

        Settle();
    }

    private static Dispatcher Start()
    {
        using ManualResetEventSlim ready = new();
        Dispatcher? dispatcher = null;
        ExceptionDispatchInfo? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                _ = new DesktopApp { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                dispatcher = Dispatcher.CurrentDispatcher;
            }
#pragma warning disable CA1031 // Whatever stops the application starting is handed to the test that asked for it, and thrown there.
            catch (Exception error)
#pragma warning restore CA1031
            {
                failure = ExceptionDispatchInfo.Capture(error);
            }

            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "WPF tests",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        failure?.Throw();
        return dispatcher!;
    }
}
