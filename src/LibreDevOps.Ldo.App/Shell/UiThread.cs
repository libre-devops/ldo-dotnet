namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// The thread a view model was made on. The engine says a thing changed on whichever thread
/// changed it; the page is told on its own, so a binding is never updated from the thread pool.
/// </summary>
internal sealed class UiThread
{
    private readonly SynchronizationContext? context = SynchronizationContext.Current;

    /// <summary>Runs an update on the view model's thread: at once when already on it, or when there is no such thread (the tests).</summary>
    /// <param name="update">The update.</param>
    public void Run(Action update)
    {
        if (context is null || SynchronizationContext.Current == context)
        {
            update();
            return;
        }

        // Post queues the update and returns at once, so it cannot deadlock; the app has no
        // JoinableTaskFactory to switch with.
#pragma warning disable VSTHRD001
        context.Post(_ => update(), null);
#pragma warning restore VSTHRD001
    }
}
