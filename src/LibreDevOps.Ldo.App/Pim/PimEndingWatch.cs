using System.Globalization;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>An activated role of the person's own that ends at a set time.</summary>
/// <param name="Key">Which role, where.</param>
/// <param name="Role">The role's name, as the PIM page shows it.</param>
/// <param name="Area">Where it is, in a word.</param>
/// <param name="Ends">When it ends.</param>
public sealed record PimEnding(RoleKey Key, string Role, string Area, DateTimeOffset Ends);

/// <summary>
/// Says when the person's own activated roles are about to end, and when they have: a note
/// <see cref="Notice" /> before, another at the end, and nothing else. It only tells: it sends
/// nothing and reads nothing, and each note is said once however often the roles are read again.
/// </summary>
public sealed class PimEndingWatch : IDisposable
{
    /// <summary>How long before a role ends the first note comes.</summary>
    public static readonly TimeSpan Notice = TimeSpan.FromMinutes(10);

    private readonly TimeProvider clock;
    private readonly Action<string> say;
    private readonly UiThread ui = new();
    private readonly HashSet<(RoleKey Key, DateTimeOffset Ends, bool Ended)> told = [];
    private List<PimEnding> endings = [];
    private ITimer? timer;
    private bool stopped;

    /// <summary>Makes the watch, watching nothing yet.</summary>
    /// <param name="clock">Tells the time, and the person's time zone for the notes.</param>
    /// <param name="say">Says a note.</param>
    public PimEndingWatch(TimeProvider clock, Action<string> say)
    {
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.say = say ?? throw new ArgumentNullException(nameof(say));
    }

    /// <summary>Raised when what is ending soon changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The roles ending within <see cref="Notice" />, soonest first.</summary>
    public IReadOnlyList<PimEnding> EndingSoon { get; private set; } = [];

    /// <summary>Watches these roles in place of the ones before: they are the roles as last read.</summary>
    /// <param name="roles">The person's activated roles with an end.</param>
    public void Watch(IEnumerable<PimEnding> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);
        DateTimeOffset now = clock.GetUtcNow();

        // A role read as ended already was never seen running here, so it is not said to end.
        endings = [.. roles.Where(role => role.Ends > now).OrderBy(role => role.Ends)];
        Check();
    }

    /// <summary>Stops watching: no more notes.</summary>
    public void Dispose()
    {
        stopped = true;
        timer?.Dispose();
        timer = null;
    }

    /// <summary>The time a role ends, in the person's own time.</summary>
    /// <param name="ends">When it ends.</param>
    /// <returns>Such as 10:42.</returns>
    public string Clock(DateTimeOffset ends) => TimeZoneInfo.ConvertTime(ends, clock.LocalTimeZone).ToString("HH:mm", CultureInfo.InvariantCulture);

    // Says what is due, then sets the timer for the next thing to say.
    private void Check()
    {
        if (stopped)
        {
            return;
        }

        DateTimeOffset now = clock.GetUtcNow();
        foreach (PimEnding role in endings)
        {
            Tell(role, now);
        }

        List<PimEnding> soon = [.. endings.Where(role => role.Ends > now && role.Ends - Notice <= now)];
        if (!soon.Select(role => role.Key).SequenceEqual(EndingSoon.Select(role => role.Key)))
        {
            EndingSoon = soon;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        Plan(now);
    }

    private void Tell(PimEnding role, DateTimeOffset now)
    {
        TextValue name = new("role", role.Role);
        TextValue area = new("area", role.Area);
        TextValue time = new("time", Clock(role.Ends));
        if (role.Ends <= now)
        {
            if (told.Add((role.Key, role.Ends, true)))
            {
                say(AppTexts.PimEnded.Format(name, area, time));
            }
        }
        else if (role.Ends - Notice <= now && told.Add((role.Key, role.Ends, false)))
        {
            int minutes = (int)Math.Ceiling((role.Ends - now).TotalMinutes);
            say(AppTexts.PimEndingSoon.Format(name, area, time, new TextValue("minutes", minutes)));
        }
    }

    // The timer is set for the soonest moment still to come: a role's notice, or its end.
    private void Plan(DateTimeOffset now)
    {
        timer?.Dispose();
        timer = null;
        DateTimeOffset? next = null;
        foreach (PimEnding role in endings)
        {
            foreach (DateTimeOffset moment in new[] { role.Ends - Notice, role.Ends })
            {
                if (moment > now && (next is null || moment < next))
                {
                    next = moment;
                }
            }
        }

        if (next is { } due)
        {
            timer = clock.CreateTimer(_ => ui.Run(Check), null, due - now, Timeout.InfiniteTimeSpan);
        }
    }
}
