using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Checks what is asked before anything is read, field by field, so a form can show each problem beside its field as it is typed.</summary>
public static class AskRules
{
    /// <summary>Checks what is asked.</summary>
    /// <param name="ask">What is asked.</param>
    /// <param name="options">The limits.</param>
    /// <returns>Every problem, in the order of the fields; none when it can be planned.</returns>
    public static IReadOnlyList<AskProblem> Check(PimAsk ask, PimOptions options)
    {
        ArgumentNullException.ThrowIfNull(ask);
        ArgumentNullException.ThrowIfNull(options);
        return ask.Action == PimAction.Deactivate ? Deactivation(ask) : Activation(ask, options);
    }

    /// <summary>Gives the text an activation sends: trimmed, or null when empty.</summary>
    /// <param name="text">The text as typed.</param>
    /// <returns>The text to send.</returns>
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static List<AskProblem> Deactivation(PimAsk ask)
    {
        List<AskProblem> problems = [];
        Given(problems, AskField.Reason, ask.Reason);
        Given(problems, AskField.Duration, ask.Duration);
        Given(problems, AskField.Ticket, ask.Ticket);
        Given(problems, AskField.TicketSystem, ask.TicketSystem);
        return problems;
    }

    private static List<AskProblem> Activation(PimAsk ask, PimOptions options)
    {
        List<AskProblem> problems = [];
        string reason = ask.Reason.Trim();
        if (reason.Length == 0)
        {
            problems.Add(Problem(AskField.Reason, CloudTexts.PimAskNoReason.With(), CloudTexts.PimAskNoReasonHint.With()));
        }
        else if (!OneLine(reason))
        {
            problems.Add(Problem(AskField.Reason, CloudTexts.PimAskReasonOneLine.With(), null));
        }
        else if (reason.Length > options.ReasonMaxLength)
        {
            problems.Add(Problem(AskField.Reason, CloudTexts.PimAskReasonLong.With(new TextValue("limit", options.ReasonMaxLength)), null));
        }

        DurationProblem(problems, ask.Duration);
        string? ticket = Clean(ask.Ticket);
        string? system = Clean(ask.TicketSystem);
        if (ticket is not null && !OneLine(ticket))
        {
            problems.Add(Problem(AskField.Ticket, CloudTexts.PimAskTicketOneLine.With(), null));
        }

        if (system is not null && !OneLine(system))
        {
            problems.Add(Problem(AskField.TicketSystem, CloudTexts.PimAskSystemOneLine.With(), null));
        }
        else if (system is not null && ticket is null)
        {
            problems.Add(Problem(AskField.TicketSystem, CloudTexts.PimAskSystemAlone.With(), null));
        }

        return problems;
    }

    private static void DurationProblem(List<AskProblem> problems, string? duration)
    {
        if (string.IsNullOrWhiteSpace(duration))
        {
            return;
        }

        try
        {
            TimeSpan span = Durations.Parse(duration);
            if (span < TimeSpan.FromMinutes(1) || span.Ticks % TimeSpan.TicksPerMinute != 0)
            {
                problems.Add(Problem(AskField.Duration, CloudTexts.PimAskWholeMinutes.With(), CloudTexts.PimDurationHint.With()));
            }
        }
        catch (InputException error)
        {
            problems.Add(new AskProblem(AskField.Duration, Core.Errors.Problem.From(error)));
        }
    }

    private static void Given(List<AskProblem> problems, AskField field, string? text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            problems.Add(Problem(field, CloudTexts.PimAskOnlyActivation.With(), null));
        }
    }

    private static bool OneLine(string text) => !text.Any(char.IsControl);

    private static AskProblem Problem(AskField field, Phrase what, Phrase? hint) => new(field, Core.Errors.Problem.Of(what, hint, ProblemKind.Input));
}
