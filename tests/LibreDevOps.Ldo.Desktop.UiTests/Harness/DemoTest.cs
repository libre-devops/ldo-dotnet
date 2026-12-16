namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>A test over a demo of its own, started before it and stopped after; a failure says what was on the screen.</summary>
public abstract class DemoTest
{
    private DemoApp? app;

    public TestContext TestContext { get; set; } = null!;

    private protected DemoApp App => app ?? throw new InvalidOperationException("The demo has not started.");

    /// <summary>Keeps a picture of the screen as it is now, named for the test and the moment.</summary>
    private protected void Picture(string moment) => _ = Screen.Save($"{TestContext.TestName}-{moment}");

    [TestInitialize]
    public void StartDemo() => app = DemoApp.Start();

    [TestCleanup]
    public void StopDemo()
    {
        if (app is null)
        {
            return;
        }

        if (TestContext.CurrentTestOutcome != UnitTestOutcome.Passed)
        {
            TestContext.WriteLine($"The screen: {Screen.Save($"{TestContext.TestName}-failed")}");
            TestContext.WriteLine(app.Describe());
        }

        app.Dispose();
        app = null;
    }
}
