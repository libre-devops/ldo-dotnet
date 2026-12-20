using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>What an HTTP request step expects, by the names a settings file gives it, as a hunt's are named.</summary>
public static class ApiExpects
{
    /// <summary>The names a settings file gives: none and some.</summary>
    public static IReadOnlyList<string> Names { get; } = ["none", "some"];

    /// <summary>The expectation a name stands for; anything for no name.</summary>
    /// <param name="name">none or some, or null.</param>
    /// <returns>The expectation.</returns>
    /// <exception cref="ArgumentException">It is not one of the names.</exception>
    public static ApiExpect FromName(string? name) => name switch
    {
        null => ApiExpect.Anything,
        "none" => ApiExpect.NoRows,
        "some" => ApiExpect.SomeRows,
        _ => throw new ArgumentException($"{name} is not one of {string.Join(", ", Names)}.", nameof(name)),
    };

    /// <summary>The name a settings file gives an expectation, or null for anything.</summary>
    /// <param name="expect">The expectation.</param>
    /// <returns>The name.</returns>
    public static string? Name(ApiExpect expect) => expect switch
    {
        ApiExpect.NoRows => "none",
        ApiExpect.SomeRows => "some",
        ApiExpect.Anything or _ => null,
    };

    /// <summary>Whether a number of rows is what was expected.</summary>
    /// <param name="expect">The expectation.</param>
    /// <param name="rows">How many rows were listed.</param>
    /// <returns>True when it is.</returns>
    public static bool Met(ApiExpect expect, int rows) => expect switch
    {
        ApiExpect.NoRows => rows == 0,
        ApiExpect.SomeRows => rows > 0,
        ApiExpect.Anything or _ => true,
    };

    /// <summary>The expectation in words, or null when anything is fine.</summary>
    /// <param name="expect">The expectation.</param>
    /// <returns>The words.</returns>
    public static Phrase? Words(ApiExpect expect) => expect switch
    {
        ApiExpect.NoRows => CoreTexts.ApisExpectNone.With(),
        ApiExpect.SomeRows => CoreTexts.ApisExpectSome.With(),
        ApiExpect.Anything or _ => null,
    };
}
