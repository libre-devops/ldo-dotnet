namespace LibreDevOps.Ldo.MicrosoftCloud.Kql;

/// <summary>What a piece of a KQL query is.</summary>
public enum KqlTokenKind
{
    /// <summary>A name: a table, a column or a variable.</summary>
    Identifier,

    /// <summary>A word of the language, such as where or summarize.</summary>
    Keyword,

    /// <summary>A name that is called, such as ago or count.</summary>
    FunctionName,

    /// <summary>A string literal, closed on its own line.</summary>
    Literal,

    /// <summary>A string literal that reaches the end of its line without closing.</summary>
    BrokenLiteral,

    /// <summary>A number, or a time span such as 30d.</summary>
    Number,

    /// <summary>A comment, from two slashes to the end of the line.</summary>
    Comment,

    /// <summary>The pipe between two operators.</summary>
    Pipe,

    /// <summary>Any other mark: a bracket, a comma, a comparison.</summary>
    Punctuation,
}
