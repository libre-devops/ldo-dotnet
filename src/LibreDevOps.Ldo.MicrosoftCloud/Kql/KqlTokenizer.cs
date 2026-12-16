namespace LibreDevOps.Ldo.MicrosoftCloud.Kql;

/// <summary>
/// Cuts a KQL query into its pieces: enough to colour it and to check its shape. It is not a parser,
/// and it never fails: text it does not know comes back as punctuation.
/// </summary>
public static class KqlTokenizer
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "and", "as", "asc", "between", "by", "consume", "contains", "contains_cs", "count", "desc", "distinct",
        "endswith", "evaluate", "extend", "externaldata", "false", "find", "first", "fork", "from", "getschema",
        "has", "has_all", "has_any", "has_cs", "hasprefix", "hassuffix", "in", "invoke", "join", "kind", "last",
        "let", "limit", "lookup", "matches", "not", "null", "nulls", "on", "or", "order", "parse", "print",
        "project", "range", "regex", "render", "sample", "search", "serialize", "sort", "startswith", "step",
        "summarize", "take", "to", "top", "true", "union", "where", "with",
        "make-series", "mv-apply", "mv-expand", "parse-where", "project-away", "project-keep",
        "project-rename", "project-reorder", "top-nested",
        "anti", "fullouter", "inner", "innerunique", "leftanti", "leftantisemi", "leftouter", "leftsemi",
        "rightanti", "rightantisemi", "rightouter", "rightsemi",
    };

    /// <summary>Cuts a query into its pieces. Space is left out: it is whatever lies between two pieces.</summary>
    /// <param name="query">The query's text.</param>
    /// <returns>The pieces, in order.</returns>
    public static IReadOnlyList<KqlToken> Tokenize(string query)
    {
        List<KqlToken> tokens = [];
        int position = 0;
        while (position < query.Length)
        {
            char current = query[position];
            if (char.IsWhiteSpace(current))
            {
                position++;
                continue;
            }

            KqlToken token = Next(query, position);
            tokens.Add(token);
            position += token.Length;
        }

        return tokens;
    }

    private static KqlToken Next(string query, int start)
    {
        char current = query[start];
        if (current == '/' && start + 1 < query.Length && query[start + 1] == '/')
        {
            return new KqlToken(KqlTokenKind.Comment, start, LineEnd(query, start) - start);
        }

        if (current is '"' or '\'')
        {
            return Literal(query, start, start, verbatim: false);
        }

        if (current == '@' && start + 1 < query.Length && query[start + 1] is '"' or '\'')
        {
            return Literal(query, start, start + 1, verbatim: true);
        }

        if (char.IsAsciiDigit(current))
        {
            return new KqlToken(KqlTokenKind.Number, start, NumberEnd(query, start) - start);
        }

        if (IsNameStart(current))
        {
            return Name(query, start);
        }

        return new KqlToken(current == '|' ? KqlTokenKind.Pipe : KqlTokenKind.Punctuation, start, 1);
    }

    private static KqlToken Literal(string query, int start, int quoteAt, bool verbatim)
    {
        char quote = query[quoteAt];
        int position = quoteAt + 1;
        while (position < query.Length && query[position] is not ('\n' or '\r'))
        {
            char current = query[position];
            if (current == quote)
            {
                // In a verbatim string a doubled quote is one quote, and the string goes on.
                if (verbatim && position + 1 < query.Length && query[position + 1] == quote)
                {
                    position += 2;
                    continue;
                }

                return new KqlToken(KqlTokenKind.Literal, start, position + 1 - start);
            }

            // Outside a verbatim string a backslash takes the next character with it.
            position += !verbatim && current == '\\' && position + 1 < query.Length ? 2 : 1;
        }

        return new KqlToken(KqlTokenKind.BrokenLiteral, start, Math.Min(position, query.Length) - start);
    }

    private static KqlToken Name(string query, int start)
    {
        int end = NameEnd(query, start);

        // A few operators are two words joined by a hyphen, such as mv-expand.
        if (end + 1 < query.Length && query[end] == '-' && IsNameStart(query[end + 1]))
        {
            int joinedEnd = NameEnd(query, end + 1);
            if (Keywords.Contains(query[start..joinedEnd]))
            {
                return new KqlToken(KqlTokenKind.Keyword, start, joinedEnd - start);
            }
        }

        string name = query[start..end];
        if (IsCalled(query, end))
        {
            return new KqlToken(KqlTokenKind.FunctionName, start, end - start);
        }

        return new KqlToken(Keywords.Contains(name) ? KqlTokenKind.Keyword : KqlTokenKind.Identifier, start, end - start);
    }

    private static bool IsCalled(string query, int position)
    {
        while (position < query.Length && query[position] is ' ' or '\t')
        {
            position++;
        }

        return position < query.Length && query[position] == '(';
    }

    private static int NumberEnd(string query, int start)
    {
        int position = start;
        while (position < query.Length && (char.IsAsciiLetterOrDigit(query[position]) || IsDecimalPoint(query, position)))
        {
            position++;
        }

        return position;
    }

    // A point belongs to a number only between two digits: 1.5 is one number, 1..5 is a range.
    private static bool IsDecimalPoint(string query, int position) =>
        query[position] == '.' && position + 1 < query.Length && char.IsAsciiDigit(query[position + 1]);

    private static int NameEnd(string query, int start)
    {
        int position = start;
        while (position < query.Length && (char.IsAsciiLetterOrDigit(query[position]) || query[position] == '_'))
        {
            position++;
        }

        return position;
    }

    private static int LineEnd(string query, int start)
    {
        int end = query.AsSpan(start).IndexOfAny('\n', '\r');
        return end < 0 ? query.Length : start + end;
    }

    private static bool IsNameStart(char character) => char.IsAsciiLetter(character) || character == '_';
}
