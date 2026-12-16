using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>What a hunt in a runbook expects to find: a check that finds otherwise needs someone to look.</summary>
public enum HuntExpect
{
    /// <summary>Whatever it finds is fine: the rows are the point.</summary>
    Anything,

    /// <summary>No rows: any row is a finding, such as a new local administrator.</summary>
    NoRows,

    /// <summary>At least one row: none means something stopped reporting, such as a heartbeat.</summary>
    SomeRows,
}

/// <summary>The expectations, by the names a settings file gives them.</summary>
public static class HuntExpects
{
    /// <summary>The names a settings file gives: none and some.</summary>
    public static IReadOnlyList<string> Names { get; } = ["none", "some"];

    /// <summary>The expectation a name stands for; anything for no name.</summary>
    /// <param name="name">none or some, or null.</param>
    /// <returns>The expectation.</returns>
    /// <exception cref="ArgumentException">It is not one of the names.</exception>
    public static HuntExpect FromName(string? name) => name switch
    {
        null => HuntExpect.Anything,
        "none" => HuntExpect.NoRows,
        "some" => HuntExpect.SomeRows,
        _ => throw new ArgumentException($"{name} is not one of {string.Join(", ", Names)}.", nameof(name)),
    };

    /// <summary>Whether a number of rows is what was expected.</summary>
    /// <param name="expect">The expectation.</param>
    /// <param name="rows">How many rows came back.</param>
    /// <returns>True when it is.</returns>
    public static bool Met(HuntExpect expect, int rows) => expect switch
    {
        HuntExpect.NoRows => rows == 0,
        HuntExpect.SomeRows => rows > 0,
        HuntExpect.Anything or _ => true,
    };

    /// <summary>The expectation in words, or null when anything is fine.</summary>
    /// <param name="expect">The expectation.</param>
    /// <returns>The words.</returns>
    public static Phrase? Words(HuntExpect expect) => expect switch
    {
        HuntExpect.NoRows => CloudTexts.HuntingExpectNone.With(),
        HuntExpect.SomeRows => CloudTexts.HuntingExpectSome.With(),
        HuntExpect.Anything or _ => null,
    };
}
