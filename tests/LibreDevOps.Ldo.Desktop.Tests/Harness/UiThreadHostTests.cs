using System.Windows.Threading;

namespace LibreDevOps.Ldo.Desktop.Tests.Harness;

[TestClass]
public sealed class UiThreadHostTests
{
    [TestMethod]
    public void A_failure_the_wpf_thread_meets_by_itself_fails_the_test_it_came_in_and_no_other()
    {
        AggregateException failed = Assert.ThrowsExactly<AggregateException>(() => UiThreadHost.Run(() =>
        {
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => throw new InvalidOperationException("A posted answer that failed."));
            UiThreadHost.Settle();
        }));

        Assert.AreEqual("A posted answer that failed.", failed.InnerExceptions.Single().Message);
        UiThreadHost.Run(UiThreadHost.Settle);
    }
}
