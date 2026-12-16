using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Kql;

/// <summary>
/// Checks a KQL query's shape before it is sent: strings and brackets that never close, and pipes with
/// nothing after them. It reads the text only and calls nothing, so it can run on every keystroke.
/// </summary>
public static class KqlLinter
{
    /// <summary>Checks a query.</summary>
    /// <param name="query">The query's text.</param>
    /// <returns>What was found, in the order it appears. Empty when nothing is wrong.</returns>
    public static IReadOnlyList<KqlFinding> Check(string query)
    {
        IReadOnlyList<KqlToken> tokens = [.. KqlTokenizer.Tokenize(query).Where(token => token.Kind != KqlTokenKind.Comment)];
        if (tokens.Count == 0)
        {
            return [new KqlFinding(KqlSeverity.Error, 1, 1, 0, 0, CloudTexts.KqlEmpty.With())];
        }

        List<KqlFinding> findings = [];
        CheckLiterals(query, tokens, findings);
        CheckBrackets(query, tokens, findings);
        CheckPipes(query, tokens, findings);
        findings.Sort((left, right) => left.Start.CompareTo(right.Start));
        return findings;
    }

    private static void CheckLiterals(string query, IReadOnlyList<KqlToken> tokens, List<KqlFinding> findings)
    {
        foreach (KqlToken token in tokens)
        {
            if (token.Kind == KqlTokenKind.BrokenLiteral)
            {
                findings.Add(At(query, token, CloudTexts.KqlLiteralOpen.With()));
            }
        }
    }

    private static void CheckBrackets(string query, IReadOnlyList<KqlToken> tokens, List<KqlFinding> findings)
    {
        Stack<KqlToken> open = new();
        foreach (KqlToken token in tokens)
        {
            if (token.Kind != KqlTokenKind.Punctuation)
            {
                continue;
            }

            char mark = query[token.Start];
            if (mark is '(' or '[' or '{')
            {
                open.Push(token);
            }
            else if (mark is ')' or ']' or '}')
            {
                if (open.Count > 0 && Closes(query[open.Peek().Start], mark))
                {
                    _ = open.Pop();
                }
                else
                {
                    findings.Add(At(query, token, CloudTexts.KqlBracketStray.With(new TextValue("bracket", mark))));
                }
            }
        }

        foreach (KqlToken token in open)
        {
            findings.Add(At(query, token, CloudTexts.KqlBracketOpen.With(new TextValue("bracket", query[token.Start]))));
        }
    }

    private static void CheckPipes(string query, IReadOnlyList<KqlToken> tokens, List<KqlFinding> findings)
    {
        if (tokens[0].Kind == KqlTokenKind.Pipe)
        {
            findings.Add(At(query, tokens[0], CloudTexts.KqlPipeFirst.With()));
        }

        for (int index = 0; index < tokens.Count; index++)
        {
            if (tokens[index].Kind != KqlTokenKind.Pipe)
            {
                continue;
            }

            bool last = index == tokens.Count - 1;
            if (last || tokens[index + 1].Kind == KqlTokenKind.Pipe || IsStatementEnd(query, tokens[index + 1]))
            {
                findings.Add(At(query, tokens[index], CloudTexts.KqlPipeEmpty.With()));
            }
        }
    }

    private static bool IsStatementEnd(string query, KqlToken token) =>
        token.Kind == KqlTokenKind.Punctuation && query[token.Start] is ';' or ')';

    private static bool Closes(char opening, char closing) => (opening, closing) is ('(', ')') or ('[', ']') or ('{', '}');

    private static KqlFinding At(string query, KqlToken token, Phrase what)
    {
        int line = 1;
        int lineStart = 0;
        for (int index = 0; index < token.Start; index++)
        {
            if (query[index] == '\n')
            {
                line++;
                lineStart = index + 1;
            }
        }

        return new KqlFinding(KqlSeverity.Error, line, token.Start - lineStart + 1, token.Start, token.Length, what);
    }
}
