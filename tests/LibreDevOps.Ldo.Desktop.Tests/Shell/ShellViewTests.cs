using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.Desktop.Shell;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests.Shell;

[TestClass]
public sealed class ShellViewTests
{
    // Signing in waits for the person in their browser, for minutes if they wander off. The header
    // offers Sign in while they are signed out, Cancel while it waits, and neither once they are in.
    [TestMethod]
    public void The_header_offers_sign_in_then_cancel_while_it_waits_then_neither() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
        using DemoNetwork network = new(clock, strict: true);
        WaitingCredentials credentials = new(clock, network.Me);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network) with { Credentials = credentials });
        SignInViewModel signIn = new(sessions.For(DemoTenant.Profile).SignIn, DemoTenant.ProfileName);
        ShellViewModel shell = new([new JiraPageViewModel(null, null, clock)], signIn, isDemo: false, "0.1.0");
        ShellView view = new() { DataContext = shell };
        view.Measure(new Size(1280, 800));
        view.Arrange(new Rect(0, 0, 1280, 800));
        view.UpdateLayout();
        Button offer = Buttons(view).Single(button => ReferenceEquals(button.Command, signIn.SignInCommand));
        Button cancel = Buttons(view).Single(button => AutomationProperties.GetAutomationId(button) == "SignInCancel");

        signIn.CheckCommand.Execute(null);
        UiThreadHost.Until(() => signIn.State == SignInState.SignedOut);
        Assert.AreEqual((Visibility.Visible, Visibility.Collapsed), (offer.Visibility, cancel.Visibility));
        Assert.AreEqual("Cancel sign-in", AutomationProperties.GetName(cancel));

        signIn.SignInCommand.Execute(null);
        UiThreadHost.Until(() => signIn.State == SignInState.SigningIn);
        Assert.AreEqual((Visibility.Collapsed, Visibility.Visible), (offer.Visibility, cancel.Visibility));
        Assert.IsTrue(cancel.Command.CanExecute(null));

        cancel.Command.Execute(null);
        UiThreadHost.Until(() => signIn.State == SignInState.SignedOut);
        Assert.AreEqual((Visibility.Visible, Visibility.Collapsed), (offer.Visibility, cancel.Visibility));

        credentials.Finishes = true;
        signIn.SignInCommand.Execute(null);
        UiThreadHost.Until(() => signIn.State == SignInState.SignedIn);
        Assert.AreEqual((Visibility.Collapsed, Visibility.Collapsed), (offer.Visibility, cancel.Visibility));
    });

    private static IEnumerable<Button> Buttons(DependencyObject under)
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(under); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(under, index);
            if (child is Button button)
            {
                yield return button;
            }

            foreach (Button below in Buttons(child))
            {
                yield return below;
            }
        }
    }

    // Signed out until a sign-in finishes; a sign-in waits, as one in a browser does, until it is
    // told to finish or is cancelled.
    private sealed class WaitingCredentials(TimeProvider clock, string me) : ICredentialFactory
    {
        public bool Finishes { get; set; }

        private bool SignedIn { get; set; }

        public IProfileCredential Create(TenantProfile profile) => new Credential(this, new DemoCredentials(clock, me).Create(profile), profile.TenantId);

        private sealed class Credential(WaitingCredentials script, IProfileCredential fine, string tenant) : IProfileCredential
        {
            public Task<AccessToken> GetTokenAsync(string scope, CancellationToken cancellationToken) => script.SignedIn
                ? fine.GetTokenAsync(scope, cancellationToken)
                : throw new SignInNeededException(CloudTexts.SignInNeeded.With(new TextValue("tenant", tenant))) { TenantId = tenant, Scope = scope };

            public async Task SignInAsync(string scope, CancellationToken cancellationToken)
            {
                if (!script.Finishes)
                {
                    await new TaskCompletionSource().Task.WaitAsync(cancellationToken);
                }

                script.SignedIn = true;
            }

            public Task SignOutAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
    }
}
