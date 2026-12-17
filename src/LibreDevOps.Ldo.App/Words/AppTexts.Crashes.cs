using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The words of a crash report and the note that tells of one.</summary>
public static partial class AppTexts
{
    /// <summary>The note after a failure the app carried on from.</summary>
    public static readonly TextEntry CrashNote = new("crash.note", "Something went wrong that the app did not expect. It carried on, and wrote what happened to {file}: send that file with a report, and restart the app if anything looks wrong.");

    /// <summary>The note after a failure no report could be written for.</summary>
    public static readonly TextEntry CrashNoteUnwritten = new("crash.note.unwritten", "Something went wrong that the app did not expect, and no report of it could be written: {error}");

    /// <summary>The first line of a report.</summary>
    public static readonly TextEntry CrashTitle = new("crash.title", "ldo-dotnet crash report: nothing in it is a token or a password, which are taken out.");

    /// <summary>The label of when.</summary>
    public static readonly TextEntry CrashWhen = new("crash.when", "When", kind: TextKind.Label);

    /// <summary>The label of where.</summary>
    public static readonly TextEntry CrashWhere = new("crash.where", "Where", kind: TextKind.Label);

    /// <summary>The label of the build.</summary>
    public static readonly TextEntry CrashBuild = new("crash.build", "Build", kind: TextKind.Label);

    /// <summary>The label of the runtime and system.</summary>
    public static readonly TextEntry CrashOn = new("crash.on", "On", kind: TextKind.Label);

    /// <summary>A failure on the window's thread.</summary>
    public static readonly TextEntry CrashWhereWindow = new("crash.where.window", "the window's thread; the app carried on unless it kept failing");

    /// <summary>A failure in a task nothing waited for.</summary>
    public static readonly TextEntry CrashWhereTask = new("crash.where.task", "a task nothing waited for; the app carried on");

    /// <summary>A failure on another thread.</summary>
    public static readonly TextEntry CrashWhereProcess = new("crash.where.process", "another thread; the app closed");
}
