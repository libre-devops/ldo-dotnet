using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.Desktop.Hunt;

/// <summary>Shows KQL in the colours of its parts, with a line under whatever the checks found.</summary>
/// <remarks>It sits under the editor's box, whose own text is clear, so the colours show through.</remarks>
public sealed class KqlTextBlock : TextBlock
{
    /// <summary>The property behind <see cref="Query" />.</summary>
    public static readonly DependencyProperty QueryProperty = DependencyProperty.Register(
        nameof(Query), typeof(string), typeof(KqlTextBlock), new PropertyMetadata(string.Empty, Changed));

    /// <summary>The property behind <see cref="Findings" />.</summary>
    public static readonly DependencyProperty FindingsProperty = DependencyProperty.Register(
        nameof(Findings), typeof(IReadOnlyList<HuntFindingViewModel>), typeof(KqlTextBlock), new PropertyMetadata(null, Changed));

    /// <summary>The property behind <see cref="MarkColour" />.</summary>
    public static readonly DependencyProperty MarkColourProperty = DependencyProperty.Register(
        nameof(MarkColour), typeof(Brush), typeof(KqlTextBlock), new PropertyMetadata(Brushes.Red, Changed));

    /// <summary>Takes the theme's colour for the lines under findings; the parts take theirs as they are made.</summary>
    public KqlTextBlock() => SetResourceReference(MarkColourProperty, "Danger.Text");

    /// <summary>The colour of the line under what the checks found.</summary>
    public Brush MarkColour
    {
        get => (Brush)GetValue(MarkColourProperty);
        set => SetValue(MarkColourProperty, value);
    }

    /// <summary>The query to show.</summary>
    public string Query
    {
        get => (string)GetValue(QueryProperty);
        set => SetValue(QueryProperty, value);
    }

    /// <summary>What the checks found in the query: each gets a line under it.</summary>
    public IReadOnlyList<HuntFindingViewModel>? Findings
    {
        get => (IReadOnlyList<HuntFindingViewModel>?)GetValue(FindingsProperty);
        set => SetValue(FindingsProperty, value);
    }

    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs change) => ((KqlTextBlock)sender).Paint();

    private void Paint()
    {
        string query = Query ?? string.Empty;
        TextDecorationCollection marks = Marks();
        Inlines.Clear();
        int at = 0;
        foreach (KqlToken token in KqlTokenizer.Tokenize(query))
        {
            if (token.Start > at)
            {
                Inlines.Add(new Run(query[at..token.Start]));
            }

            Run run = new(query.Substring(token.Start, token.Length));
            if (ColourFor(token.Kind) is string colour)
            {
                // By name, so that a change of theme or of the code's colours shows at once.
                run.SetResourceReference(TextElement.ForegroundProperty, colour);
            }

            // Comments are set apart by their shape too, not by colour alone.
            if (token.Kind == KqlTokenKind.Comment)
            {
                run.FontStyle = FontStyles.Italic;
            }

            if (IsMarked(token))
            {
                run.TextDecorations = marks;
            }

            Inlines.Add(run);
            at = token.Start + token.Length;
        }

        if (at < query.Length)
        {
            Inlines.Add(new Run(query[at..]));
        }
    }

    private bool IsMarked(KqlToken token)
    {
        foreach (HuntFindingViewModel finding in Findings ?? [])
        {
            if (token.Start < finding.Start + finding.Length && finding.Start < token.Start + token.Length)
            {
                return true;
            }
        }

        return false;
    }

    private TextDecorationCollection Marks()
    {
        TextDecoration line = new() { Location = TextDecorationLocation.Underline, Pen = new Pen(MarkColour, 1.5), PenOffset = 2 };
        return [line];
    }

    private static string? ColourFor(KqlTokenKind kind) => kind switch
    {
        KqlTokenKind.Keyword or KqlTokenKind.Pipe => "Syntax.Keyword",
        KqlTokenKind.FunctionName => "Syntax.Function",
        KqlTokenKind.Literal or KqlTokenKind.BrokenLiteral => "Syntax.Literal",
        KqlTokenKind.Number => "Syntax.Number",
        KqlTokenKind.Comment => "Syntax.Comment",
        KqlTokenKind.Identifier or KqlTokenKind.Punctuation => null,
        _ => null,
    };
}
