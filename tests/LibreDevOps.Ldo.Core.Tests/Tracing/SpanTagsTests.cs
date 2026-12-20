using System.Diagnostics;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Tracing;

[TestClass]
public sealed class SpanTagsTests
{
    private static readonly TextEntry Bad = new("test.tags.bad", "The name {name} cannot be used.");

    [TestMethod]
    public void A_failure_by_one_of_ours_says_its_class_and_code_and_never_its_text()
    {
        using Activity span = new("work");
        _ = span.Start();

        SpanTags.Failed(span, new InputException(Bad.With(new TextValue("name", "typed-by-someone"))));

        Assert.AreEqual(("failed", "LibreDevOps.Ldo.Core.Errors.InputException"), (span.GetTagItem(SpanTags.Outcome), span.GetTagItem(SpanTags.ErrorType)));
        Assert.AreEqual((ActivityStatusCode.Error, "test.tags.bad"), (span.Status, span.StatusDescription));
        Assert.IsFalse(span.TagObjects.Any(tag => $"{tag.Value}".Contains("typed-by-someone", StringComparison.Ordinal)));
        Assert.IsTrue(span.TagObjects.All(tag => SpanTags.Allowed.Contains(tag.Key)));
    }

    [TestMethod]
    public void Any_other_failure_says_only_its_class()
    {
        using Activity span = new("work");
        _ = span.Start();

        SpanTags.Failed(span, new InvalidOperationException("a secret in the text"));

        Assert.AreEqual("System.InvalidOperationException", span.GetTagItem(SpanTags.ErrorType));
        Assert.AreEqual((ActivityStatusCode.Error, null), (span.Status, span.StatusDescription));
    }

    [TestMethod]
    public void Being_stopped_is_no_failure()
    {
        using Activity span = new("work");
        _ = span.Start();

        SpanTags.Cancelled(span);

        Assert.AreEqual(("cancelled", ActivityStatusCode.Unset), (span.GetTagItem(SpanTags.Outcome), span.Status));
        Assert.IsNull(span.GetTagItem(SpanTags.ErrorType));
    }

    [TestMethod]
    public void A_preview_says_so_with_a_tag_of_its_own()
    {
        using Activity span = new("work");
        _ = span.Start();

        SpanTags.Previewed(span);

        Assert.AreEqual(true, span.GetTagItem(SpanTags.Preview));
        Assert.IsTrue(span.TagObjects.All(tag => SpanTags.Allowed.Contains(tag.Key)));
    }

    [TestMethod]
    public void With_nothing_listening_there_is_nothing_to_write()
    {
        SpanTags.Code(null, new CodeSite("f", "x.cs", 1));
        SpanTags.Ended(null, "succeeded");
        SpanTags.Previewed(null);
        SpanTags.Cancelled(null);
        SpanTags.Failed(null, new InvalidOperationException());
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => SpanTags.Failed(null, (Exception)null!));
    }
}
