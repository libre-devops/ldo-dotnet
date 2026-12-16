using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the runbook page.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name in the list of pages.</summary>
    public static readonly TextEntry RunsName = new("runs.name", "Daily checks");

    /// <summary>The prompt line above the page's title.</summary>
    public static readonly TextEntry RunsPrompt = new("runs.prompt", "$ ldo run {id}", kind: TextKind.Decoration);

    /// <summary>The button that runs the whole runbook.</summary>
    public static readonly TextEntry RunsRun = new("runs.run", "Run {name}");

    /// <summary>The button that runs what did not finish.</summary>
    public static readonly TextEntry RunsAgain = new("runs.again", "Run again from this step");

    /// <summary>The heading of the diagram.</summary>
    public static readonly TextEntry RunsDiagram = new("runs.diagram", "workflow", kind: TextKind.Label);

    /// <summary>A step that has not started.</summary>
    public static readonly TextEntry RunsStateWaiting = new("runs.state.waiting", "Waiting");

    /// <summary>A step that is running.</summary>
    public static readonly TextEntry RunsStateRunning = new("runs.state.running", "Running");

    /// <summary>A step that succeeded.</summary>
    public static readonly TextEntry RunsStateSucceeded = new("runs.state.succeeded", "Done");

    /// <summary>A step that failed.</summary>
    public static readonly TextEntry RunsStateFailed = new("runs.state.failed", "Failed");

    /// <summary>A step that was skipped.</summary>
    public static readonly TextEntry RunsStateSkipped = new("runs.state.skipped", "Skipped");

    /// <summary>The line under a step that succeeded.</summary>
    public static readonly TextEntry RunsLineSucceeded = new("runs.line.succeeded", "Done in {seconds} s");

    /// <summary>The line under a step that failed.</summary>
    public static readonly TextEntry RunsLineFailed = new("runs.line.failed", "Failed after {seconds} s");

    /// <summary>The kind of step that checks a sign-in.</summary>
    public static readonly TextEntry RunsKindSignIn = new("runs.kind.signin", "Sign-in");

    /// <summary>The kind of step that activates a role.</summary>
    public static readonly TextEntry RunsKindElevate = new("runs.kind.elevate", "PIM");

    /// <summary>The kind of step that runs a query.</summary>
    public static readonly TextEntry RunsKindQuery = new("runs.kind.query", "Hunt");

    /// <summary>The kind of step that records findings.</summary>
    public static readonly TextEntry RunsKindRecord = new("runs.kind.record", "Record");

    /// <summary>What a step that has not run has to show.</summary>
    public static readonly TextEntry RunsWhyWaiting = new("runs.why.waiting", "This step has not run yet.");

    /// <summary>What a running step has to show.</summary>
    public static readonly TextEntry RunsWhyRunning = new("runs.why.running", "Running now.");

    /// <summary>Why a step was skipped.</summary>
    public static readonly TextEntry RunsWhySkipped = new("runs.why.skipped", "Skipped, because a step before it did not finish. Nothing was sent.");

    /// <summary>A step stopped with an error that is not one of the app's own.</summary>
    public static readonly TextEntry RunsCrashed = new("runs.crashed", "This step stopped with an error the app did not expect ({error}).");

    /// <summary>What to do about a step that stopped unexpectedly.</summary>
    public static readonly TextEntry RunsCrashedHint = new("runs.crashed.hint", "The other steps are not affected. Run again from this step; if it stops again, report it.");

    /// <summary>The run's summary before any run.</summary>
    public static readonly TextEntry RunsSummaryIdle = new("runs.summary.idle", "Not run yet.");

    /// <summary>The run's summary while it runs.</summary>
    public static readonly TextEntry RunsSummaryRunning = new("runs.summary.running", "Running: {done} of {count} steps done.");

    /// <summary>The run's summary when every step succeeded.</summary>
    public static readonly TextEntry RunsSummaryDone = new("runs.summary.done", "All {count} steps done in {seconds} s.");

    /// <summary>The run's summary when a step did not finish.</summary>
    public static readonly TextEntry RunsSummaryStopped = new("runs.summary.stopped", "{done} of {count} steps done. Put right what failed, then run again from that step: the rest is kept.");

    /// <summary>Heading in a step's detail: its purpose.</summary>
    public static readonly TextEntry RunsDetailPurpose = new("runs.detail.purpose", "what this step does", kind: TextKind.Label);

    /// <summary>Heading in a step's detail: what it will send.</summary>
    public static readonly TextEntry RunsDetailPlan = new("runs.detail.plan", "what it sends", kind: TextKind.Label);

    /// <summary>Heading in a step's detail: what came back.</summary>
    public static readonly TextEntry RunsDetailResult = new("runs.detail.result", "what came back", kind: TextKind.Label);
}
