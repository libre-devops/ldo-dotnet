using System.Windows.Threading;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests;

[TestClass]
public sealed class UiContextTests
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 1, 12, 9, 0, 0, TimeSpan.Zero));

    // Every other test runs inside a running dispatcher, which the app is not in until app.Run:
    // this one makes and starts the demo as Program does, with no context yet, then lets the
    // dispatcher run, and says on which thread each change to a list on show came.
    [TestMethod]
    public void Made_and_started_as_the_app_is_before_wpf_runs_reads_and_timers_come_back_on_the_ui_thread() => UiThreadHost.Run(() =>
    {
        SynchronizationContext? running = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            UiContext.Install(Dispatcher.CurrentDispatcher);

            // The demo's own wait, so an answer comes back from the clock's timer as it does in the app.
            using AppHost host = new(_ => Composition.Demo(clock, TimeSpan.FromMilliseconds(300)));
            IncidentsPageViewModel incidents = host.Shell.Pages.OfType<IncidentsPageViewModel>().Single();
            List<bool> onUiThread = [];
            incidents.Rows.CollectionChanged += (_, _) => onUiThread.Add(SynchronizationContext.Current is DispatcherSynchronizationContext);
            host.Shell.Toasts.Items.CollectionChanged += (_, _) => onUiThread.Add(SynchronizationContext.Current is DispatcherSynchronizationContext);

            host.Current.Start();
            host.Shell.Toasts.Show(new ToastEventArgs("A note that goes by itself.", false));
            UiThreadHost.Until(() =>
            {
                UiThreadHost.Advance(clock, TimeSpan.FromMilliseconds(300));
                return incidents.HasRows && !incidents.IsLoading && host.Shell.Toasts.Items.Count == 0;
            });

            Assert.IsGreaterThan(2, onUiThread.Count);
            Assert.IsTrue(onUiThread.TrueForAll(each => each), "Every change to the queue and the notes came on the UI thread.");
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(running);
        }
    });

    [TestMethod]
    public void The_context_goes_on_the_dispatchers_own_thread_alone() => UiThreadHost.Run(() =>
    {
        Dispatcher ui = Dispatcher.CurrentDispatcher;
        InvalidOperationException? refused = null;
        Thread other = new(() => refused = Assert.ThrowsExactly<InvalidOperationException>(() => UiContext.Install(ui)));
        other.Start();
        other.Join();

        Assert.IsNotNull(refused);
        Assert.ThrowsExactly<ArgumentNullException>(() => UiContext.Install(null!));
    });
}
