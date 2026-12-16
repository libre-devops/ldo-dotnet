using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Kql;

[TestClass]
public sealed class KqlTokenizerTests
{
    [TestMethod]
    public void A_query_is_cut_into_names_words_calls_marks_and_literals()
    {
        const string Query = "DeviceLogonEvents | where Timestamp > ago(1d) and LogonType == \"Network\"";

        string[] seen = [.. KqlTokenizer.Tokenize(Query).Select(token => $"{token.Kind}:{Query.Substring(token.Start, token.Length)}")];

        string[] expected =
        [
            "Identifier:DeviceLogonEvents", "Pipe:|", "Keyword:where", "Identifier:Timestamp", "Punctuation:>",
            "FunctionName:ago", "Punctuation:(", "Number:1d", "Punctuation:)", "Keyword:and", "Identifier:LogonType",
            "Punctuation:=", "Punctuation:=", "Literal:\"Network\"",
        ];
        CollectionAssert.AreEqual(expected, seen);
    }

    [TestMethod]
    [DataRow("mv-expand", KqlTokenKind.Keyword)]
    [DataRow("project-away", KqlTokenKind.Keyword)]
    [DataRow("summarize", KqlTokenKind.Keyword)]
    [DataRow("DeviceEvents", KqlTokenKind.Identifier)]
    [DataRow("// where is this", KqlTokenKind.Comment)]
    [DataRow("'it\\'s'", KqlTokenKind.Literal)]
    [DataRow("@\"C:\\Temp\\\"", KqlTokenKind.Literal)]
    [DataRow("@'say ''hi'''", KqlTokenKind.Literal)]
    [DataRow("\"never closed", KqlTokenKind.BrokenLiteral)]
    [DataRow("1.5", KqlTokenKind.Number)]
    [DataRow("30m", KqlTokenKind.Number)]
    public void One_piece_is_one_token_of_its_kind(string text, KqlTokenKind kind)
    {
        IReadOnlyList<KqlToken> tokens = KqlTokenizer.Tokenize(text);

        Assert.HasCount(1, tokens);
        Assert.AreEqual(new KqlToken(kind, 0, text.Length), tokens[0]);
    }

    [TestMethod]
    public void A_name_minus_a_name_is_not_one_word_unless_the_language_knows_it() =>
        Assert.HasCount(3, KqlTokenizer.Tokenize("Total-Failed"));

    [TestMethod]
    public void A_range_of_two_numbers_is_two_numbers()
    {
        const string Query = "range x from 1..5";

        KqlToken[] numbers = [.. KqlTokenizer.Tokenize(Query).Where(token => token.Kind == KqlTokenKind.Number)];

        Assert.HasCount(2, numbers);
        Assert.AreEqual("1", Query.Substring(numbers[0].Start, numbers[0].Length));
        Assert.AreEqual("5", Query.Substring(numbers[1].Start, numbers[1].Length));
    }

    [TestMethod]
    public void A_broken_string_stops_at_the_end_of_its_line()
    {
        const string Query = "T | where A == \"open\n| take 5";

        KqlToken broken = KqlTokenizer.Tokenize(Query).Single(token => token.Kind == KqlTokenKind.BrokenLiteral);

        Assert.AreEqual("\"open", Query.Substring(broken.Start, broken.Length));
        Assert.AreEqual(KqlTokenKind.Keyword, KqlTokenizer.Tokenize(Query)[^2].Kind);
    }

    [TestMethod]
    public void Nothing_and_only_space_give_no_tokens()
    {
        Assert.IsEmpty(KqlTokenizer.Tokenize(string.Empty));
        Assert.IsEmpty(KqlTokenizer.Tokenize(" \r\n\t "));
    }
}
