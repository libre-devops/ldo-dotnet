using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The sentences of the Microsoft layer. This part: what the KQL checks say.</summary>
public static partial class CloudTexts
{
    /// <summary>The query has nothing in it but space and comments.</summary>
    public static readonly TextEntry KqlEmpty = new("kql.empty", "The query is empty.");

    /// <summary>A string literal runs to the end of its line.</summary>
    public static readonly TextEntry KqlLiteralOpen = new("kql.literal.open", "This string is never closed.");

    /// <summary>An opening bracket has no partner.</summary>
    public static readonly TextEntry KqlBracketOpen = new("kql.bracket.open", "This {bracket} is never closed.");

    /// <summary>A closing bracket has no partner, or closes the wrong kind.</summary>
    public static readonly TextEntry KqlBracketStray = new("kql.bracket.stray", "This {bracket} closes nothing.");

    /// <summary>A pipe with no operator after it.</summary>
    public static readonly TextEntry KqlPipeEmpty = new("kql.pipe.empty", "Nothing follows this pipe: an operator such as where or project is missing.");

    /// <summary>The query begins with a pipe.</summary>
    public static readonly TextEntry KqlPipeFirst = new("kql.pipe.first", "The query starts with a pipe: name a table first.");

    /// <summary>What Microsoft's KQL parser said, in its own words, with its code to look it up by.</summary>
    public static readonly TextEntry KqlKusto = new("kql.kusto", "{message} ({code})");
}
