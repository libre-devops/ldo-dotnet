using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step checking Defender XDR's cases.</summary>
public static partial class CloudTexts
{
    /// <summary>The label of the line saying which cases a cases check lists.</summary>
    public static readonly TextEntry CaseStepShow = new("case.step.show", "cases", kind: TextKind.Label);

    /// <summary>Which cases: open ones overdue or due within a day.</summary>
    public static readonly TextEntry CaseStepShowSla = new("case.step.show.sla", "open, overdue or due within a day (due date or SLA)");

    /// <summary>Which cases: open ones nobody owns.</summary>
    public static readonly TextEntry CaseStepShowUnassigned = new("case.step.show.unassigned", "open, with no owner");

    /// <summary>Which cases: every open one.</summary>
    public static readonly TextEntry CaseStepShowOpen = new("case.step.show.open", "all open");

    /// <summary>No open case overdue or due within a day.</summary>
    public static readonly TextEntry CaseStepNoneSla = new("case.step.none.sla", "No open cases are overdue or due within a day.");

    /// <summary>One open case overdue or due within a day.</summary>
    public static readonly TextEntry CaseStepOneSla = new("case.step.one.sla", "1 open case is overdue or due within a day.");

    /// <summary>Some open cases overdue or due within a day.</summary>
    public static readonly TextEntry CaseStepManySla = new("case.step.many.sla", "{count} open cases are overdue or due within a day.");

    /// <summary>No open case without an owner.</summary>
    public static readonly TextEntry CaseStepNoneUnassigned = new("case.step.none.unassigned", "No open cases without an owner.");

    /// <summary>One open case without an owner.</summary>
    public static readonly TextEntry CaseStepOneUnassigned = new("case.step.one.unassigned", "1 open case has no owner.");

    /// <summary>Some open cases without an owner.</summary>
    public static readonly TextEntry CaseStepManyUnassigned = new("case.step.many.unassigned", "{count} open cases have no owner.");

    /// <summary>No open case.</summary>
    public static readonly TextEntry CaseStepNoneOpen = new("case.step.none.open", "No open cases.");

    /// <summary>One open case.</summary>
    public static readonly TextEntry CaseStepOneOpen = new("case.step.one.open", "1 open case.");

    /// <summary>Some open cases.</summary>
    public static readonly TextEntry CaseStepManyOpen = new("case.step.many.open", "{count} open cases.");

    /// <summary>A case's worst service level, breached and still open, and how long ago.</summary>
    public static readonly TextEntry CaseStepSlaBreached = new("case.step.sla.breached", "Breached {span} ago");

    /// <summary>A case's worst service level, close to being breached, and how long is left.</summary>
    public static readonly TextEntry CaseStepSlaAtRisk = new("case.step.sla.at.risk", "At risk: {span} left");

    /// <summary>A case's worst service level, on track, and how long is left.</summary>
    public static readonly TextEntry CaseStepSlaActive = new("case.step.sla.active", "On track: {span} left");

    /// <summary>A case's worst service level, paused.</summary>
    public static readonly TextEntry CaseStepSlaPaused = new("case.step.sla.paused", "Paused");

    /// <summary>A case's worst service level, completed in time.</summary>
    public static readonly TextEntry CaseStepSlaMet = new("case.step.sla.met", "Met");

    /// <summary>A case's worst service level, completed after it was breached.</summary>
    public static readonly TextEntry CaseStepSlaClosedBreached = new("case.step.sla.closed.breached", "Completed, breached");

    /// <summary>A span of under an hour.</summary>
    public static readonly TextEntry CaseStepSpanMinutes = new("case.step.span.minutes", "{minutes} min");

    /// <summary>A span of under a day.</summary>
    public static readonly TextEntry CaseStepSpanHours = new("case.step.span.hours", "{hours} h {minutes} min");

    /// <summary>A span of a day or more.</summary>
    public static readonly TextEntry CaseStepSpanDays = new("case.step.span.days", "{days} d");

    /// <summary>The label of the line saying the table lists only the first of the cases.</summary>
    public static readonly TextEntry CaseStepListed = new("case.step.listed", "showing", kind: TextKind.Label);

    /// <summary>The table lists only the first of the cases.</summary>
    public static readonly TextEntry CaseStepListedFirst = new("case.step.listed.first", "first {most} of {count}, most urgent first");
}
