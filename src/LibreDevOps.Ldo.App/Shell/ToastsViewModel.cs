using System.Collections.ObjectModel;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// The notes in the corner of the window, newest last. At most <see cref="MostShown" /> show; each
/// goes after <see cref="Stay" /> unless it tells of a failure, and is kept while the pointer or the
/// focus is on it, its time starting again when they leave.
/// </summary>
public sealed class ToastsViewModel
{
    /// <summary>How many notes show at once: a fourth pushes the oldest out.</summary>
    public const int MostShown = 3;

    /// <summary>How long a note stays.</summary>
    public static readonly TimeSpan Stay = TimeSpan.FromSeconds(6);

    private readonly TimeProvider clock;
    private readonly Action<string>? open;
    private readonly UiThread ui = new();
    private readonly Dictionary<ToastViewModel, ITimer> timers = [];

    /// <summary>Starts with no notes.</summary>
    /// <param name="clock">Tells the time, for how long a note stays.</param>
    /// <param name="open">Shows a page by its id, for a note about one; null when there are no pages to show.</param>
    public ToastsViewModel(TimeProvider clock, Action<string>? open = null)
    {
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.open = open;
    }

    /// <summary>The notes showing, oldest first.</summary>
    public ObservableCollection<ToastViewModel> Items { get; } = [];

    /// <summary>Shows a note.</summary>
    /// <param name="note">The note.</param>
    public void Show(ToastEventArgs note)
    {
        ArgumentNullException.ThrowIfNull(note);
        ToastViewModel toast = new(note, Close, Held, open);
        Items.Add(toast);
        while (Items.Count > MostShown)
        {
            Close(Items[0]);
        }

        Time(toast);
    }

    private void Held(ToastViewModel toast)
    {
        if (toast.IsHeld)
        {
            Untime(toast);
        }
        else if (Items.Contains(toast))
        {
            Time(toast);
        }
    }

    // A failure, or a note asking something of the person, waits to be closed; anything else goes
    // after a while, on the thread the notes live on.
    private void Time(ToastViewModel toast)
    {
        Untime(toast);
        if (!toast.Stays && !toast.IsHeld)
        {
            timers[toast] = clock.CreateTimer(_ => ui.Run(() => Close(toast)), null, Stay, Timeout.InfiniteTimeSpan);
        }
    }

    private void Untime(ToastViewModel toast)
    {
        if (timers.Remove(toast, out ITimer? timer))
        {
            timer.Dispose();
        }
    }

    private void Close(ToastViewModel toast)
    {
        Untime(toast);
        _ = Items.Remove(toast);
    }
}
