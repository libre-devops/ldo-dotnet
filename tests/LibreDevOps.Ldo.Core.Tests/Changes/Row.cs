using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Changes;

/// <summary>A row of a plan, for tests.</summary>
internal sealed record Row : PlannedChange
{
    private static readonly TextEntry Why = new("test.row.why", "Assigned outright, not activated.");

    public static Row Will(string key) => new() { Key = key, Name = "Role " + key, State = PlannedState.WillChange };

    public static Row Same(string key) => new() { Key = key, Name = "Role " + key, State = PlannedState.AsAskedAlready };

    public static Row Alone(string key) => new() { Key = key, Name = "Role " + key, State = PlannedState.LeftAlone, Problem = Problem.Of(Why.With()) };

    public static Row Unread(string key) => new() { Key = key, Name = "Role " + key, State = PlannedState.CannotPlan, Problem = Problem.Of(Why.With()) };
}
