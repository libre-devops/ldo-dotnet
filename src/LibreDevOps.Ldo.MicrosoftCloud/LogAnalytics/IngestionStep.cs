using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

/// <summary>
/// A runbook step that reads which tables a Log Analytics (or Sentinel) workspace is receiving,
/// from its Usage table, as <c>ldo logs ingestion</c> does, changing nothing. A table that has
/// received nothing for longer than the step allows needs a look, the one quiet longest first; so
/// does a workspace where no table received anything in the whole window.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="workspace">Runs the query in the workspace, or null when neither the step nor the profile names one.</param>
/// <param name="dependsOn">The steps it waits for.</param>
/// <param name="clock">Tells the time, to say how long each table has been quiet.</param>
/// <param name="days">How many days back to look.</param>
/// <param name="quietHours">How many hours without data makes a table quiet.</param>
public sealed class IngestionStep(
    string id,
    Phrase name,
    Phrase purpose,
    IWorkspaceQuery? workspace,
    IReadOnlyList<string> dependsOn,
    TimeProvider clock,
    int days = 30,
    int quietHours = 24)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The columns of its table, in order: what a hunt after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Table", "LastData", "QuietFor", "GB", "BillableGB", "Solutions"];

    /// <summary>How many days back to look.</summary>
    public int Days { get; } = days;

    /// <summary>How many hours without data makes a table quiet.</summary>
    public int QuietHours { get; } = quietHours;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        .. workspace is null ? Array.Empty<StepFact>() : [new StepFact(CloudTexts.LogsWorkspace.With(), workspace.Workspace.Value)],
        new StepFact(CloudTexts.IngestionLooksBack.With(), CloudTexts.IngestionDays.Format(new TextValue("days", days))),
        new StepFact(CloudTexts.IngestionQuietAfter.With(), CloudTexts.IngestionHours.Format(new TextValue("hours", quietHours))),
    ];

    /// <inheritdoc />
    /// <exception cref="ConfigException">Neither the step nor the profile names a workspace.</exception>
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        if (workspace is null)
        {
            throw new ConfigException(CloudTexts.IngestionNoWorkspace.With(), CloudTexts.IngestionNoWorkspaceHint.With());
        }

        HuntResult result = await workspace.QueryAsync(Ingestion.Query(TimeSpan.FromDays(Days)), TimeSpan.FromDays(Days), cancellationToken).ConfigureAwait(false);
        DateTimeOffset now = clock.GetUtcNow();
        TimeSpan after = TimeSpan.FromHours(QuietHours);
        IReadOnlyList<TableIngestion> tables = Ingestion.ByQuietest(Ingestion.Read(result), now, after);
        int quiet = tables.Count(table => table.Quiet(now, after));
        StepFact[] warnings = [.. result.Warnings.Select(warning => new StepFact(CloudTexts.IngestionWarning.With(), warning))];
        // Partial results may leave out the tables it looks for: the summary says so, and the read is incomplete.
        return new StepOutcome(result.Summary(Summary(tables, quiet)), warnings, new StepTable(Columns, [.. tables.Select(table => Row(table, now))]), NeedsAttention: quiet > 0 || tables.Count == 0, Incomplete: result.IsPartial);
    }

    // How long, as ldo writes it: 2d 04h, 3h 07m, 12m.
    internal static string Compact(TimeSpan span) => span switch
    {
        { Days: > 0 } => string.Create(CultureInfo.InvariantCulture, $"{span.Days}d {span.Hours:00}h"),
        { Hours: > 0 } => string.Create(CultureInfo.InvariantCulture, $"{span.Hours}h {span.Minutes:00}m"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{span.Minutes}m"),
    };

    private static IReadOnlyList<string> Row(TableIngestion table, DateTimeOffset now) =>
    [
        table.Table,
        table.LastData?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty,
        table.QuietFor(now) is { } silence ? Compact(silence) : string.Empty,
        table.Gigabytes.ToString("N3", CultureInfo.InvariantCulture),
        table.BillableGigabytes.ToString("N3", CultureInfo.InvariantCulture),
        string.Join(", ", table.Solutions),
    ];

    private Phrase Summary(IReadOnlyList<TableIngestion> tables, int quiet)
    {
        TextValue hours = new("hours", QuietHours);
        if (tables.Count == 0)
        {
            return CloudTexts.IngestionEmpty.With(new TextValue("days", Days));
        }

        return quiet switch
        {
            0 => CloudTexts.IngestionFine.With(
                new TextValue("count", tables.Count),
                new TextValue("days", Days),
                hours,
                new TextValue("gigabytes", tables.Sum(table => table.Gigabytes).ToString("N2", CultureInfo.InvariantCulture)),
                new TextValue("billable", tables.Sum(table => table.BillableGigabytes).ToString("N2", CultureInfo.InvariantCulture))),
            1 => CloudTexts.IngestionQuietOne.With(new TextValue("count", tables.Count), hours),
            _ => CloudTexts.IngestionQuietMany.With(new TextValue("quiet", quiet), new TextValue("count", tables.Count), hours),
        };
    }
}
