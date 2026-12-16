using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>What went wrong, as a person is shown it: a sentence, a hint, and what the service said.</summary>
/// <param name="Code">The sentence's id, which tests and views compare.</param>
/// <param name="Text">The sentence.</param>
/// <param name="Hint">What to do about it, or null.</param>
/// <param name="Status">The HTTP status, when a service answered.</param>
/// <param name="ServiceCode">The service's own error code, when it gave one.</param>
/// <param name="RequestId">The service's id for the request, for a support case.</param>
public sealed record Problem(string Code, string Text, string? Hint, int? Status, string? ServiceCode, string? RequestId)
{
    /// <summary>What sort of thing went wrong.</summary>
    public ProblemKind Kind { get; init; } = ProblemKind.Other;

    /// <summary>The hint's id, or null with no hint.</summary>
    public string? HintCode { get; init; }

    /// <summary>The resource a sign-in is needed for, when that is the problem.</summary>
    public string? SignInScope { get; init; }

    /// <summary>Makes the problem an error stands for.</summary>
    /// <param name="error">The error. One of the app's own is shown by its sentences; a time limit is a problem of no answer; anything else is named by its type alone, never by its text.</param>
    /// <returns>The problem.</returns>
    public static Problem From(Exception error) => error switch
    {
        SignInNeededException signIn => Of(signIn, ProblemKind.SignInNeeded) with { SignInScope = signIn.Scope },
        ApiException { Status: not null } refused => Of(refused, ProblemKind.Refused),
        ApiException unanswered => Of(unanswered, ProblemKind.NoAnswer),
        InputException or ConfigException => Of((LdoException)error, ProblemKind.Input),
        LdoException other => Of(other, ProblemKind.Other),
        OperationCanceledException => Of(CoreTexts.ProblemTimedOut.With(), CoreTexts.ProblemTimedOutHint.With(), ProblemKind.NoAnswer),
        _ => Of(CoreTexts.ProblemUnexpected.With(new TextValue("error", error.GetType().Name)), CoreTexts.ProblemUnexpectedHint.With()),
    };

    /// <summary>Makes a problem from a sentence and a hint.</summary>
    /// <param name="what">What went wrong.</param>
    /// <param name="hint">What to do about it.</param>
    /// <param name="kind">What sort of thing it is.</param>
    /// <returns>The problem.</returns>
    public static Problem Of(Phrase what, Phrase? hint = null, ProblemKind kind = ProblemKind.Other) =>
        new(what.Code, what.ToString(), hint?.ToString(), null, null, null) { Kind = kind, HintCode = hint?.Code };

    private static Problem Of(LdoException error, ProblemKind kind)
    {
        ApiException? api = error as ApiException;
        return Of(error.What, error.Hint, kind) with { Status = api?.Status, ServiceCode = api?.ServiceCode, RequestId = api?.RequestId };
    }
}
