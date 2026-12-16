using System.IO;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Desktop.Shell;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests.Screens;

/// <summary>
/// Draws each page over the made-up tenant, off screen, and keeps the pictures in a screens folder
/// beside the tests. They are how a change to the look is seen without opening the app.
/// </summary>
[TestClass]
public sealed class ScreenTests
{
    private const int Width = 1280;
    private const int Height = 800;
    private const string RailColour = "#161b22";
    private const string PageColour = "#0d1117";

    [TestMethod]
    public void The_hunting_page_draws_its_editor_and_the_table_a_run_gives() => UiThreadHost.Run(() =>
    {
        ShellViewModel shell = Shell();
        HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
        shell.CurrentPage = hunt;
        hunt.RunCommand.Execute(null);

        Picture picture = Draw(shell, "hunt");

        Assert.IsNotNull(hunt.Result);
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_hunting_page_draws_what_the_checks_found() => UiThreadHost.Run(() =>
    {
        ShellViewModel shell = Shell();
        HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
        shell.CurrentPage = hunt;
        hunt.Query = "DeviceLogonEvents\n| where AccountName == \"a.fraser\n| summarize Logons = count( by DeviceName\n| ";

        Picture picture = Draw(shell, "hunt-problems");

        Assert.IsTrue(hunt.HasProblems);
        Assert.IsFalse(hunt.RunCommand.CanExecute(null));
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_pim_page_draws_its_roles() => UiThreadHost.Run(() =>
    {
        ShellViewModel shell = Shell();
        PimPageViewModel pim = shell.Pages.OfType<PimPageViewModel>().Single();
        shell.CurrentPage = pim;

        Picture picture = Draw(shell, "pim");

        Assert.HasCount(8, pim.Rows);
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_pim_page_draws_what_an_action_would_do() => UiThreadHost.Run(() =>
    {
        ShellViewModel shell = Shell();
        PimPageViewModel pim = shell.Pages.OfType<PimPageViewModel>().Single();
        shell.CurrentPage = pim;
        pim.ShowPlanCommand.Execute(pim.Rows[1]);

        Picture picture = Draw(shell, "pim-plan");

        Assert.IsTrue(pim.HasPlan);
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_runbook_page_draws_its_steps_as_a_diagram() => UiThreadHost.Run(() =>
    {
        ShellViewModel shell = Shell(Clock());
        RunbookPageViewModel runs = shell.Pages.OfType<RunbookPageViewModel>().Single();
        shell.CurrentPage = runs;

        Picture picture = Draw(shell, "runs");

        Assert.HasCount(6, runs.Steps);
        Assert.IsTrue(runs.Steps.All(step => step.State == StepState.Waiting));
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_runbook_page_fills_in_as_the_run_goes_and_keeps_the_rest_when_a_step_fails() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        ShellViewModel shell = Shell(clock);
        RunbookPageViewModel runs = shell.Pages.OfType<RunbookPageViewModel>().Single();
        shell.CurrentPage = runs;

        // Part of the way: signed in, the role active, one hunt back and two still out.
        runs.RunCommand.Execute(null);
        Pass(clock, seconds: 1.9);
        runs.SelectedStep = runs.Steps.Single(step => step.Id == "updates");
        Picture during = Draw(shell, "runs-running");
        Assert.AreEqual("Succeeded Succeeded Running Running Succeeded Waiting", States(runs));

        // To the end: the record step fails, as an expired sign-in would, and is chosen.
        Pass(clock, seconds: 3);
        Picture failed = Draw(shell, "runs-failed");
        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded Succeeded Failed", States(runs));
        Assert.AreEqual("jira", runs.SelectedStep.Id);
        Assert.IsTrue(runs.RunAgainCommand.CanExecute(null));

        // Again from that step: only it runs, and it reads what the hunts gave.
        runs.RunAgainCommand.Execute(null);
        Pass(clock, seconds: 2);
        Picture recorded = Draw(shell, "runs-recorded");
        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded", States(runs));

        runs.SelectedStep = runs.Steps.Single(step => step.Id == "updates");
        Picture done = Draw(shell, "runs-done");

        AssertDrawn(during);
        AssertDrawn(failed);
        AssertDrawn(recorded);
        AssertDrawn(done);
    });

    private static FakeTimeProvider Clock() => new(new DateTimeOffset(2026, 1, 12, 9, 0, 0, TimeSpan.Zero));

    private static ShellViewModel Shell() => Shell(Clock());

    private static ShellViewModel Shell(FakeTimeProvider clock) => Composition.Demo(clock);

    // Time goes by in small steps, as it would, and the page catches up after each.
    private static void Pass(FakeTimeProvider clock, double seconds)
    {
        for (double gone = 0; gone < seconds - 0.001; gone += 0.1)
        {
            UiThreadHost.Advance(clock, TimeSpan.FromSeconds(0.1));
        }
    }

    private static string States(RunbookPageViewModel runs) => string.Join(' ', runs.Steps.Select(step => step.State));

    private static Picture Draw(ShellViewModel shell, string name) =>
        Picture.Of(new ShellView { DataContext = shell }, Width, Height, name);

    private static void AssertDrawn(Picture picture)
    {
        Assert.IsTrue(File.Exists(picture.Path));
        Assert.AreEqual(RailColour, picture.ColourAt(4, 400));
        Assert.AreEqual(PageColour, picture.ColourAt(Width - 4, 60));

        // Text, icons and tints: a page that lost its words or its theme would hold a handful.
        Assert.IsGreaterThan(200, picture.Colours);
    }
}
