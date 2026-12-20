namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the steps the core runs itself.</summary>
public static partial class CoreTexts
{
    /// <summary>A manual check answered Done with no note: its summary.</summary>
    public static readonly TextEntry ManualDone = new("runbook.manual.done", "Done.");

    /// <summary>A manual check answered Skip: its summary.</summary>
    public static readonly TextEntry ManualSkipped = new("runbook.manual.skipped", "Skipped.");

    /// <summary>A manual check in a preview, which asks nothing: its summary.</summary>
    public static readonly TextEntry ManualPreview = new("runbook.manual.preview", "Not asked in a preview. A run asks for Done, Found something or Skip here.");
}
