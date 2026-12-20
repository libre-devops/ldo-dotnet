using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// Runs the shift start's runbook once a day, from its time, while the app is open: at once when
/// the app is opened later than that, or when the time comes while it is open. A runbook that
/// only reads runs by itself and a note says so; one that changes something, or asks for something
/// at Run, is only offered, in a note that stays until it is closed, and runs when the person
/// presses Run. Nothing runs before the app has started.
/// </summary>
public sealed class ShiftStartWatch : IDisposable
{
    /// <summary>How often it looks at the clock: often enough to start within a minute of the time, and to notice a computer woken from sleep.</summary>
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(1);

    private readonly TimeProvider clock;
    private readonly Action<ShiftStart> keep;
    private readonly Func<string, RunbookPageViewModel?> find;
    private readonly Action<ToastEventArgs> say;
    private readonly UiThread ui = new();
    private ITimer? timer;
    private bool stopped;

    /// <summary>Makes the watch, which does nothing until it is started.</summary>
    /// <param name="clock">Tells the time, and the person's time zone.</param>
    /// <param name="kept">The shift start as kept.</param>
    /// <param name="keep">Keeps the shift start each time it changes, the day it was done included.</param>
    /// <param name="find">The runbook page of an id, or null when there is none now.</param>
    /// <param name="say">Puts a note in the corner.</param>
    public ShiftStartWatch(TimeProvider clock, ShiftStart kept, Action<ShiftStart> keep, Func<string, RunbookPageViewModel?> find, Action<ToastEventArgs> say)
    {
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        Current = kept ?? throw new ArgumentNullException(nameof(kept));
        this.keep = keep ?? throw new ArgumentNullException(nameof(keep));
        this.find = find ?? throw new ArgumentNullException(nameof(find));
        this.say = say ?? throw new ArgumentNullException(nameof(say));
    }

    /// <summary>The shift start as it stands.</summary>
    public ShiftStart Current { get; private set; }

    /// <summary>Whether it has started watching.</summary>
    public bool Started => timer is not null;

    /// <summary>The day it is now, in the person's own time.</summary>
    public DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    /// <summary>Whether its time today has come.</summary>
    public bool PastToday => TimeOnly.FromDateTime(clock.GetLocalNow().DateTime) >= Current.At;

    /// <summary>Starts watching: what is due now is done now, the rest when it comes.</summary>
    public void Start()
    {
        if (stopped || Started)
        {
            return;
        }

        timer = clock.CreateTimer(_ => ui.Run(Check), null, Every, Every);
        Check();
    }

    /// <summary>
    /// Sets the runbook and the time. One set for a time already past today starts tomorrow, so
    /// choosing it never runs it there and then.
    /// </summary>
    /// <param name="page">The runbook page's id, or null to turn it off.</param>
    /// <param name="at">The time of day.</param>
    public void Set(string? page, TimeOnly at)
    {
        if (Current.Page == page && Current.At == at)
        {
            return;
        }

        Current = new ShiftStart(page, at);
        Current = Current with { Done = PastToday ? Today : null };
        keep(Current);
    }

    /// <summary>Stops watching: nothing more runs.</summary>
    public void Dispose()
    {
        stopped = true;
        timer?.Dispose();
        timer = null;
    }

    private void Check()
    {
        if (stopped || Current.Page is not { } id || Current.Done == Today || !PastToday)
        {
            return;
        }

        // A preview under way is not the shift's run: the day isn't done, and the next look runs it once the preview ends.
        if (find(id) is { IsRunning: true, IsPreview: true })
        {
            return;
        }

        Current = Current with { Done = Today };
        keep(Current);
        if (find(id) is not { } page)
        {
            say(new ToastEventArgs(AppTexts.ShiftGone.Format(), stays: true));
            return;
        }

        TextValue name = new("name", page.Title);
        if (page.IsRunning)
        {
            return;
        }

        if (page.WaitsForPerson is { } why)
        {
            say(new ToastEventArgs(AppTexts.ShiftReady.Format(name, new TextValue("why", why)), stays: true, opens: page.Id));
            return;
        }

        page.RunCommand.Execute(null);
        say(new ToastEventArgs(AppTexts.ShiftRunning.Format(name), opens: page.Id));
    }
}
