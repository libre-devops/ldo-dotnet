using System.Windows.Threading;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>Gives the UI thread WPF's synchronisation context before anything is made on it.</summary>
internal static class UiContext
{
    /// <summary>
    /// Gives the calling thread its dispatcher's synchronisation context. WPF sets one only once
    /// its dispatcher runs, in <c>Application.Run</c>, but the app is made, and its first reads
    /// begin, before that. A page takes the context it is made under, to come back to from a
    /// timer, and a read comes back after a wait to the context it began under: with none, both
    /// would carry on on the thread pool and change what is on show from there, which WPF answers
    /// by stopping the app. With the dispatcher's, what comes back waits for the dispatcher to
    /// run, then runs on the UI thread.
    /// </summary>
    /// <param name="dispatcher">The calling thread's dispatcher.</param>
    public static void Install(Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (!dispatcher.CheckAccess())
        {
            throw new InvalidOperationException("The context goes on the dispatcher's own thread.");
        }

        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
    }
}
