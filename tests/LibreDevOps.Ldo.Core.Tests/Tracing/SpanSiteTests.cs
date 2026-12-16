using System.Diagnostics;
using System.Runtime.CompilerServices;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Testing.Tracing;

namespace LibreDevOps.Ldo.Core.Tests.Tracing;

[TestClass]
public sealed class SpanSiteTests : IDisposable
{
    private const string SourceName = "LibreDevOps.Ldo.Tests.SpanSite";
    private static readonly ActivitySource Source = new(SourceName);
    private static readonly SpanSite Spans = new(Source, typeof(SpanSiteTests));
    private readonly SpanRecorder recorder = new(SourceName);

    public void Dispose() => recorder.Dispose();

    [TestMethod]
    public void A_span_is_stamped_with_the_method_file_and_line_that_started_it()
    {
        (Activity? span, int line) = (Spans.Start("work", ActivityKind.Client), Line());
        span?.Dispose();

        Activity stopped = recorder.Named("work");
        Assert.AreEqual(ActivityKind.Client, stopped.Kind);
        Assert.AreEqual(
            new CodeSite("LibreDevOps.Ldo.Core.Tests.Tracing.SpanSiteTests.A_span_is_stamped_with_the_method_file_and_line_that_started_it", "tests/LibreDevOps.Ldo.Core.Tests/Tracing/SpanSiteTests.cs", line),
            SpanTags.ReadCode(stopped));
    }

    [TestMethod]
    public void Nothing_is_started_when_nothing_listens()
    {
        using ActivitySource unheard = new("LibreDevOps.Ldo.Tests.Unheard");

        Assert.IsNull(new SpanSite(unheard, typeof(SpanSiteTests)).Start("work"));
        Assert.IsNull(new SpanSite(unheard, typeof(SpanSiteTests)).StartRoot("work").Span);
    }

    [TestMethod]
    public void A_root_starts_a_trace_of_its_own_linked_to_what_it_follows_and_puts_the_current_span_back()
    {
        using Activity outer = Spans.Start("outer")!;
        ActivityContext planned = new(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);

        Activity? inside;
        using (RootSpan root = Spans.StartRoot("root", planned))
        {
            inside = Activity.Current;
            Assert.AreSame(root.Span, inside);
        }

        Assert.AreSame(outer, Activity.Current);
        Activity stopped = recorder.Named("root");
        Assert.IsNull(stopped.ParentId);
        Assert.AreNotEqual(outer.TraceId, stopped.TraceId);
        Assert.AreEqual(planned, stopped.Links.Single().Context);
        Assert.AreEqual("LibreDevOps.Ldo.Core.Tests.Tracing.SpanSiteTests.A_root_starts_a_trace_of_its_own_linked_to_what_it_follows_and_puts_the_current_span_back", SpanTags.ReadCode(stopped).Function);
    }

    [TestMethod]
    public void A_root_with_nothing_to_follow_has_no_link_and_a_span_under_it_is_its_child()
    {
        using (Spans.StartRoot("root"))
        {
            Spans.Start("child")?.Dispose();
        }

        Activity rooted = recorder.Named("root");
        Assert.IsEmpty(rooted.Links);
        Assert.AreEqual(rooted.SpanId, recorder.Named("child").ParentSpanId);
        Assert.IsNull(Activity.Current);
    }

    [TestMethod]
    public void A_run_goes_under_the_current_span_linked_to_what_it_follows_or_starts_a_trace_with_none()
    {
        ActivityContext planned = new(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);
        using (Spans.StartRun("alone", planned))
        {
        }

        using (Activity outer = Spans.Start("outer")!)
        {
            using (Spans.StartRun("under", planned))
            {
                Spans.Start("inside")?.Dispose();
            }

            Assert.AreSame(outer, Activity.Current);
        }

        Activity alone = recorder.Named("alone");
        Activity under = recorder.Named("under");
        Assert.AreEqual((null, planned), (alone.ParentId, alone.Links.Single().Context));
        Assert.AreEqual((recorder.Named("outer").SpanId, planned), (under.ParentSpanId, under.Links.Single().Context));
        Assert.AreSame(recorder.Named("outer"), under.Parent);
        Assert.AreEqual(under.SpanId, recorder.Named("inside").ParentSpanId);
        Assert.AreEqual("LibreDevOps.Ldo.Core.Tests.Tracing.SpanSiteTests.A_run_goes_under_the_current_span_linked_to_what_it_follows_or_starts_a_trace_with_none", SpanTags.ReadCode(under).Function);
    }

    [TestMethod]
    public void A_span_no_site_started_reads_as_no_code()
    {
        using Activity bare = new("bare");

        Assert.AreEqual(new CodeSite(string.Empty, string.Empty, 0), SpanTags.ReadCode(bare));
    }

    [TestMethod]
    public void It_needs_a_source_and_an_owner()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new SpanSite(null!, typeof(SpanSiteTests)));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new SpanSite(Source, null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => SpanTags.ReadCode(null!));
    }

    private static int Line([CallerLineNumber] int line = 0) => line;
}
