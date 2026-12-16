using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>
/// Starts the spans of one class, each stamped with the method, file and line that started it, which the compiler gives:
/// a name on a span is always one that searching the repository finds.
/// </summary>
/// <param name="source">The source the spans come from.</param>
/// <param name="owner">The class that starts them: its full name is the first part of each span's function.</param>
public sealed class SpanSite(ActivitySource source, Type owner)
{
    private readonly ActivitySource source = source ?? throw new ArgumentNullException(nameof(source));
    private readonly string owner = (owner ?? throw new ArgumentNullException(nameof(owner))).FullName ?? owner.Name;

    /// <summary>Starts a span under the current one, if anything is listening.</summary>
    /// <param name="name">The span's name: a fixed word or a route's template, never a value a person typed.</param>
    /// <param name="kind">What kind of span it is.</param>
    /// <param name="member">Given by the compiler.</param>
    /// <param name="file">Given by the compiler.</param>
    /// <param name="line">Given by the compiler.</param>
    /// <returns>The span, which the caller stops by disposing it; null when nothing is listening.</returns>
    public Activity? Start(string name, ActivityKind kind = ActivityKind.Internal, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        Activity? span = source.StartActivity(name, kind);
        SpanTags.Code(span, Site(member, file, line));
        return span;
    }

    /// <summary>
    /// Starts a span of its own trace, with no parent whatever span is current: a person's action starts here, and
    /// whatever came before it is at most a link, such as the plan a confirmed change was read in.
    /// </summary>
    /// <param name="name">The span's name: a fixed word, never a value a person typed.</param>
    /// <param name="linkedTo">The span this one follows from, if any.</param>
    /// <param name="member">Given by the compiler.</param>
    /// <param name="file">Given by the compiler.</param>
    /// <param name="line">Given by the compiler.</param>
    /// <returns>The root, which stops the span and puts the earlier current span back when it is disposed.</returns>
    public RootSpan StartRoot(string name, ActivityContext linkedTo = default, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        Activity? earlier = Activity.Current;

        // A span with no parent given takes the current one: it is cleared first, so this one starts a trace.
        Activity.Current = null;
        ActivityLink[]? links = linkedTo == default ? null : [new ActivityLink(linkedTo)];
        Activity? span = source.StartActivity(name, ActivityKind.Internal, default(ActivityContext), null, links);
        SpanTags.Code(span, Site(member, file, line));
        return new RootSpan(span, earlier);
    }

    /// <summary>
    /// Starts the span of a run that follows from earlier work: under the current span when there is one, such as the
    /// runbook step that planned and sends it, or as a trace of its own when a click starts it. Either way it is linked
    /// to the span it follows from.
    /// </summary>
    /// <param name="name">The span's name: a fixed word, never a value a person typed.</param>
    /// <param name="linkedTo">The span this one follows from, if any.</param>
    /// <param name="member">Given by the compiler.</param>
    /// <param name="file">Given by the compiler.</param>
    /// <param name="line">Given by the compiler.</param>
    /// <returns>The span, which puts the earlier current span back when it is disposed.</returns>
    public RootSpan StartRun(string name, ActivityContext linkedTo = default, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (Activity.Current is not { } current)
        {
            return StartRoot(name, linkedTo, member, file, line);
        }

        // No parent is given, so the current span is taken as one: given its context instead, the
        // span would know its parent's ids but not the span itself, and the pane could not walk up.
        ActivityLink[]? links = linkedTo == default ? null : [new ActivityLink(linkedTo)];
        Activity? span = source.StartActivity(name, ActivityKind.Internal, default(ActivityContext), null, links);
        SpanTags.Code(span, Site(member, file, line));
        return new RootSpan(span, current);
    }

    private CodeSite Site(string member, string file, int line) => new($"{owner}.{member}", SourcePath.FromRepositoryRoot(file), line);
}
