using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The words of a crash report and the note that tells of one.</summary>
public static partial class AppTexts
{
    /// <summary>The note after a failure the app carried on from.</summary>
    public static readonly TextEntry CrashNote = new("crash.note", "An unexpected error occurred. Details were saved to {file}; attach it to a bug report. Restart the app if it stops working correctly.");

    /// <summary>The note after a failure no report could be written for.</summary>
    public static readonly TextEntry CrashNoteUnwritten = new("crash.note.unwritten", "An unexpected error occurred, and the crash report couldn't be saved: {error}");

    /// <summary>The first line of a report.</summary>
    public static readonly TextEntry CrashTitle = new("crash.title", "ldo-dotnet crash report. Tokens and passwords are removed.");

    /// <summary>The label of when.</summary>
    public static readonly TextEntry CrashWhen = new("crash.when", "When", kind: TextKind.Label);

    /// <summary>The label of where.</summary>
    public static readonly TextEntry CrashWhere = new("crash.where", "Where", kind: TextKind.Label);

    /// <summary>The label of the build.</summary>
    public static readonly TextEntry CrashBuild = new("crash.build", "Build", kind: TextKind.Label);

    /// <summary>The label of the runtime and system.</summary>
    public static readonly TextEntry CrashOn = new("crash.on", "Runtime", kind: TextKind.Label);

    /// <summary>A failure on the window's thread.</summary>
    public static readonly TextEntry CrashWhereWindow = new("crash.where.window", "UI thread; the app continued unless the error repeated");

    /// <summary>A failure in a task nothing waited for.</summary>
    public static readonly TextEntry CrashWhereTask = new("crash.where.task", "unobserved task; the app continued");

    /// <summary>A failure on another thread.</summary>
    public static readonly TextEntry CrashWhereProcess = new("crash.where.process", "background thread; the app closed");
}
