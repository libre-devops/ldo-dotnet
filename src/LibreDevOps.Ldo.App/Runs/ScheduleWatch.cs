using System.ComponentModel;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// Runs the scheduled runbooks, each at most once a day on its days, from its time, while the app
/// is open: at once when the app is opened later than that, or when the time comes while it is
/// open. A day the app is not open is not made up later. A runbook that only reads runs by itself
/// and a note says so; one that changes something, or asks for something at Run, is only offered,
/// in a note that stays until it is closed, and runs when the person presses Run. Runbooks due at
/// once run one after the other, in the order of their times, and none runs while it is running
/// already. A preview under way is not a run: a runbook due while it is previewed runs once the
/// preview ends. Nothing runs before the watch has started. Times and days are this computer's own.
/// </summary>
public sealed class ScheduleWatch : IDisposable
{
    /// <summary>How often it looks at the clock: often enough to start within a minute of the time, and to notice a computer woken from sleep.</summary>
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(1);

    private readonly TimeProvider clock;
    private readonly Action<IReadOnlyList<Schedule>> keep;
    private readonly Func<string, RunbookPageViewModel?> find;
    private readonly Action<ToastEventArgs> say;
    private readonly UiThread ui = new();

    // The pages due to run by themselves, by id, waiting for the one before them to finish.
    private readonly Queue<string> waiting = new();
    private RunbookPageViewModel? running;
    private ITimer? timer;
    private bool stopped;

    /// <summary>Makes the watch, which does nothing until it is started.</summary>
    /// <param name="clock">Tells the time, and this computer's time zone, which the schedules' times and days are in.</param>
    /// <param name="kept">The schedules as kept.</param>
    /// <param name="keep">Keeps the schedules each time they change, the day each was done included.</param>
    /// <param name="find">The runbook page of a page's id, or null when there is none now.</param>
    /// <param name="say">Puts a note in the corner.</param>
    public ScheduleWatch(TimeProvider clock, IReadOnlyList<Schedule> kept, Action<IReadOnlyList<Schedule>> keep, Func<string, RunbookPageViewModel?> find, Action<ToastEventArgs> say)
    {
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        ArgumentNullException.ThrowIfNull(kept);
        this.keep = keep ?? throw new ArgumentNullException(nameof(keep));
        this.find = find ?? throw new ArgumentNullException(nameof(find));
        this.say = say ?? throw new ArgumentNullException(nameof(say));
        Schedules = InOrder(kept);
    }

    /// <summary>Raised when a schedule is added, changed or removed, or is done for the day.</summary>
    public event EventHandler? Changed;

    /// <summary>The schedules as they stand, in the order of their times.</summary>
    public IReadOnlyList<Schedule> Schedules { get; private set; }

    /// <summary>Whether it has started watching.</summary>
    public bool Started => timer is not null;

    /// <summary>The day it is now, in this computer's time.</summary>
    public DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    /// <summary>The time of day it is now, in this computer's time.</summary>
    public TimeOnly Now => TimeOnly.FromDateTime(clock.GetLocalNow().DateTime);

    /// <summary>This computer's time zone, which the schedules' times and days are in.</summary>
    public TimeZoneInfo Zone => clock.LocalTimeZone;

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
    /// A schedule as adding or changing one keeps it. One set for a time already past today starts
    /// tomorrow, so a choice never runs anything there and then; one changed keeps the day it was
    /// done, so a change never runs a schedule twice in a day. A schedule not changed is kept as it is.
    /// </summary>
    /// <param name="runbook">The runbook's id.</param>
    /// <param name="at">The time of day.</param>
    /// <param name="days">The days of the week.</param>
    /// <param name="was">The schedule being changed; null for a new one.</param>
    /// <returns>The schedule.</returns>
    public Schedule Made(string runbook, TimeOnly at, ScheduleDays days, Schedule? was = null) =>
        was is not null && was.Runbook == runbook && was.At == at && was.Days == days
            ? was
            : new Schedule(runbook, at, days, was?.Done, at <= Now ? Today.AddDays(1) : null);

    /// <summary>Adds a schedule.</summary>
    /// <param name="runbook">The runbook's id.</param>
    /// <param name="at">The time of day.</param>
    /// <param name="days">The days of the week: one at least.</param>
    public void Add(string runbook, TimeOnly at, ScheduleDays days)
    {
        ArgumentException.ThrowIfNullOrEmpty(runbook);
        Put([.. Schedules, Made(runbook, at, Some(days))]);
    }

    /// <summary>Changes a schedule in place: its runbook, time and days. Setting it as it is keeps nothing.</summary>
    /// <param name="index">Where it is in <see cref="Schedules" />.</param>
    /// <param name="runbook">The runbook's id.</param>
    /// <param name="at">The time of day.</param>
    /// <param name="days">The days of the week: one at least.</param>
    public void Change(int index, string runbook, TimeOnly at, ScheduleDays days)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Schedules.Count);
        ArgumentException.ThrowIfNullOrEmpty(runbook);
        Schedule was = Schedules[index];
        Schedule changed = Made(runbook, at, Some(days), was);
        if (changed != was)
        {
            List<Schedule> all = [.. Schedules];
            all[index] = changed;
            Put(all);
        }
    }

    /// <summary>Removes a schedule.</summary>
    /// <param name="index">Where it is in <see cref="Schedules" />.</param>
    public void Remove(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Schedules.Count);
        List<Schedule> all = [.. Schedules];
        all.RemoveAt(index);
        Put(all);
    }

    /// <summary>Stops watching: nothing more runs, and a runbook waiting its turn is let go.</summary>
    public void Dispose()
    {
        stopped = true;
        timer?.Dispose();
        timer = null;
        waiting.Clear();
        if (running is not null)
        {
            running.PropertyChanged -= Ended;
            running = null;
        }
    }

    // A schedule runs on one day at least: the form asks for one before it adds or saves.
    private static ScheduleDays Some(ScheduleDays days)
    {
        ScheduleDays chosen = days & ScheduleDays.EveryDay;
        return chosen == ScheduleDays.None ? throw new ArgumentOutOfRangeException(nameof(days)) : chosen;
    }

    // The earliest first; schedules at the same time keep their order.
    private static List<Schedule> InOrder(IEnumerable<Schedule> schedules) => [.. schedules.OrderBy(schedule => schedule.At)];

    private void Put(IEnumerable<Schedule> schedules)
    {
        Schedules = InOrder(schedules);
        keep(Schedules);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Check()
    {
        if (stopped)
        {
            return;
        }

        DateOnly today = Today;
        TimeOnly now = Now;

        // A schedule whose runbook is being previewed isn't done for the day: a later look runs it
        // once the preview ends.
        List<Schedule> due = [.. Schedules.Where(schedule => schedule.IsDue(today, now) && !Previewing(find(RunbookPageViewModel.IdFor(schedule.Runbook))))];
        if (due.Count > 0)
        {
            // Done for the day before anything runs: a runbook that fails, or a note closed, is not
            // offered again today.
            Put(Schedules.Select(schedule => due.Contains(schedule) ? schedule with { Done = today, Starts = null } : schedule));
            foreach (string runbook in due.Select(schedule => schedule.Runbook).Distinct(StringComparer.Ordinal))
            {
                Due(runbook);
            }
        }

        // Each look also starts a runbook left waiting behind a preview that has ended since.
        Next();
    }

    // A preview sends nothing and is no one's run: a runbook being previewed runs once it ends.
    private static bool Previewing(RunbookPageViewModel? page) => page is { IsRunning: true, IsPreview: true };

    // What one runbook due now does: it is said to be gone, left to run when it is running already
    // or waiting its turn, offered when it waits for the person, and otherwise waits its turn.
    private void Due(string runbook)
    {
        string id = RunbookPageViewModel.IdFor(runbook);
        if (find(id) is not { } page)
        {
            say(new ToastEventArgs(AppTexts.ScheduleGone.Format(new TextValue("runbook", runbook)), stays: true));
            return;
        }

        if (page.IsRunning || waiting.Contains(id))
        {
            return;
        }

        if (page.WaitsForPerson is { } why)
        {
            Offer(page, why);
            return;
        }

        waiting.Enqueue(id);
    }

    private void Offer(RunbookPageViewModel page, string why) =>
        say(new ToastEventArgs(AppTexts.ScheduleReady.Format(new TextValue("name", page.Title), new TextValue("why", why)), stays: true, opens: page.Id));

    // Starts the next runbook waiting its turn once the one before it has finished. Each is looked
    // at again as it starts: it may have gone, been started by the person, or changed so that it
    // waits for them. One the person is previewing waits on behind the rest, for a later look; each
    // is looked at once here, so that one never holds up the others.
    private void Next()
    {
        for (int looks = waiting.Count; looks > 0 && !stopped && running is null && waiting.TryDequeue(out string? id); looks--)
        {
            if (Previewing(find(id)))
            {
                waiting.Enqueue(id);
                continue;
            }

            if (find(id) is not { } page || page.IsRunning)
            {
                continue;
            }

            if (page.WaitsForPerson is { } why)
            {
                Offer(page, why);
                continue;
            }

            if (!page.RunCommand.CanExecute(null))
            {
                continue;
            }

            running = page;
            page.PropertyChanged += Ended;
            say(new ToastEventArgs(AppTexts.ScheduleRunning.Format(new TextValue("name", page.Title)), opens: page.Id));
            page.RunCommand.Execute(null);

            // A run that never started frees the turn here; one that ended at once has freed it already.
            if (running == page && !page.IsRunning)
            {
                page.PropertyChanged -= Ended;
                running = null;
            }
        }
    }

    private void Ended(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RunbookPageViewModel.IsRunning) || sender is not RunbookPageViewModel { IsRunning: false } page || page != running)
        {
            return;
        }

        page.PropertyChanged -= Ended;
        running = null;
        ui.Run(Next);
    }
}
