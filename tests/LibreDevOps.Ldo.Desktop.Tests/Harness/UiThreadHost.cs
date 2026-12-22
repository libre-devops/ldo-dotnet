using System.Diagnostics;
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
    private static readonly Lock StrayLock = new();
    private static readonly List<Exception> Strays = [];

    /// <summary>
    /// Runs a test's body on the WPF thread. What it throws is thrown again to the test, and so is
    /// a failure of anything else the thread ran meanwhile, or since the test before.
    /// </summary>
    /// <remarks>
    /// Without that, a failure in work the thread does by itself (a binding's clean-up, a posted
    /// answer) stopped the whole test run, losing every result and the name of the test it came in.
    /// </remarks>
    public static void Run(Action action)
    {
        Owner.Value.Invoke(action);
        Exception[] strays;
        lock (StrayLock)
        {
            strays = [.. Strays];
            Strays.Clear();
        }

        if (strays.Length > 0)
        {
            throw new AggregateException("The WPF thread failed outside the test's own code, during it or since the test before.", strays);
        }
    }

    /// <summary>
    /// Lets everything waiting for the WPF thread have its turn: what a view model posted back to
    /// it, bindings, layout. Call it from inside <see cref="Run" />.
    /// </summary>
    public static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>
    /// Lets the WPF thread take its turns until something is true: for work the engine does on
    /// the thread pool, which posts its answer back. Call it from inside <see cref="Run" />.
    /// </summary>
    /// <exception cref="TimeoutException">It was not true within ten seconds.</exception>
    public static void Until(Func<bool> done)
    {
        long started = Stopwatch.GetTimestamp();
        Settle();
        while (!done())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(10))
            {
                throw new TimeoutException("The page did not catch up within ten seconds.");
            }

            Thread.Sleep(5);
            Settle();
        }
    }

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
        Thread thread = new(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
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

        // Made on the WPF thread through Invoke, which hands a failure back here to be thrown.
        dispatcher!.Invoke(() => _ = new DesktopApp { ShutdownMode = ShutdownMode.OnExplicitShutdown });
        dispatcher.UnhandledException += (_, failure) =>
        {
            lock (StrayLock)
            {
                Strays.Add(failure.Exception);
            }

            failure.Handled = true;
        };
        return dispatcher;
    }
}
