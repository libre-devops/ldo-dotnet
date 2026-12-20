using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>
/// What a screen reader says for a line of a list, and for a control on a line that would sound
/// the same as the next line's without it.
/// </summary>
public static partial class AppTexts
{
    /// <summary>A runbook's step, and how it stands.</summary>
    public static readonly TextEntry SpokenStep = new("spoken.step", "{name}, {status}");

    /// <summary>A role, and where it applies.</summary>
    public static readonly TextEntry SpokenRole = new("spoken.role", "{role}, {scope}");

    /// <summary>A request waiting on the person: who asked, and for what.</summary>
    public static readonly TextEntry SpokenApproval = new("spoken.approval", "{who}: {role}, {scope}");

    /// <summary>A Jira issue.</summary>
    public static readonly TextEntry SpokenIssue = new("spoken.issue", "{key}: {summary}");

    /// <summary>A request the app sent, and its answer.</summary>
    public static readonly TextEntry SpokenRequest = new("spoken.request", "{method} {address}, {status}");

    /// <summary>A shortcut and what it does.</summary>
    public static readonly TextEntry SpokenShortcut = new("spoken.shortcut", "{keys}: {what}");

    /// <summary>A fact and its value.</summary>
    public static readonly TextEntry SpokenFact = new("spoken.fact", "{label}: {value}");

    /// <summary>A run, when it was, and how it ended.</summary>
    public static readonly TextEntry SpokenRun = new("spoken.run", "{when} {time}, {outcome}");

    /// <summary>What a client analyzer found, and how much it matters.</summary>
    public static readonly TextEntry SpokenFinding = new("spoken.finding", "{severity}: {check}");

    /// <summary>The tick on a line, named for it.</summary>
    public static readonly TextEntry SpokenTick = new("spoken.tick", "Select {item}");

    /// <summary>A button on a line, named for what it does to that line.</summary>
    public static readonly TextEntry SpokenAct = new("spoken.act", "{action} {item}");

    /// <summary>A sign-in: when, to what, and how it went.</summary>
    public static readonly TextEntry SpokenSignIn = new("spoken.sign.in", "{when}: {app}, {result}");

    /// <summary>An event on a device's timeline.</summary>
    public static readonly TextEntry SpokenEvent = new("spoken.event", "{time}, {kind}: {action}");

    /// <summary>Where an indicator was seen.</summary>
    public static readonly TextEntry SpokenSighting = new("spoken.sighting", "{indicator} in {table}, {column}");

    /// <summary>The button that closes a note, naming the note.</summary>
    public static readonly TextEntry SpokenCloseNote = new("spoken.close.note", "Close notification: {text}");

    /// <summary>The name a screen reader gives a note's Open button, which shows the page it is about.</summary>
    public static readonly TextEntry SpokenOpenNote = new("spoken.open.note", "Open page for notification: {text}");

    /// <summary>What a screen reader says for a note's Undo button, naming the note.</summary>
    public static readonly TextEntry SpokenUndoNote = new("spoken.undo.note", "Undo for notification: {text}");
}
