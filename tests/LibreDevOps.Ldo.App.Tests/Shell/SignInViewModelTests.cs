using System.Collections.Concurrent;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class SignInViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ScriptedCredentials credentials;
    private readonly ProfileSessions sessions;

    public SignInViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        credentials = new ScriptedCredentials(clock, network.Me, TokenAnswer.Fine);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network) with { Credentials = credentials });
    }

    private ProfileSignIn Session => sessions.For(DemoTenant.Profile).SignIn;

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public void Before_a_check_it_says_so_and_offers_nothing_but_a_check()
    {
        SignInViewModel signIn = new(Session, DemoTenant.ProfileName);

        Assert.AreEqual((SignInState.NotChecked, SignInTone.Quiet, "not checked", false), (signIn.State, signIn.Tone, signIn.Text, signIn.CanSignIn));
        Assert.AreEqual("Click to check the sign-in again.", signIn.Detail);
        Assert.AreEqual(DemoTenant.ProfileName, signIn.ProfileName);
        Assert.IsFalse(signIn.SignInCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task A_check_that_finds_a_sign_in_shows_who_and_where()
    {
        SignInViewModel signIn = new(Session, DemoTenant.ProfileName);

        await signIn.CheckCommand.ExecuteAsync(null);

        Assert.AreEqual((SignInState.SignedIn, SignInTone.Good, "Avery Quinn", false), (signIn.State, signIn.Tone, signIn.Text, signIn.CanSignIn));
        Assert.AreEqual($"Signed in to tenant {DemoTenant.TenantId} as Avery Quinn.", signIn.Detail);
    }

    [TestMethod]
    [DataRow(TokenAnswer.NeedsPerson, SignInState.SignedOut, "signed out")]
    [DataRow(TokenAnswer.Lapsed, SignInState.Lapsed, "sign-in expired")]
    public async Task A_sign_in_the_person_must_make_offers_the_button_and_the_button_signs_in(TokenAnswer answer, SignInState state, string text)
    {
        credentials.Answer = answer;
        SignInViewModel signIn = new(Session, DemoTenant.ProfileName);
        await signIn.CheckCommand.ExecuteAsync(null);

        Assert.AreEqual((state, SignInTone.Attention, text, true), (signIn.State, signIn.Tone, signIn.Text, signIn.CanSignIn));
        StringAssert.Contains(signIn.Detail, DemoTenant.TenantId, StringComparison.Ordinal);
        Assert.IsTrue(signIn.SignInCommand.CanExecute(null));

        await signIn.SignInCommand.ExecuteAsync(null);

        Assert.AreEqual((SignInState.SignedIn, "Avery Quinn", 1), (signIn.State, signIn.Text, credentials.SignIns));
        Assert.IsFalse(signIn.SignInCommand.CanExecute(null));
    }

    // A sign-in given up on in the browser ends as failed, so the button is there to try again.
    [TestMethod]
    public async Task A_sign_in_that_failed_says_so_and_can_be_tried_again()
    {
        credentials.Answer = TokenAnswer.Broken;
        SignInViewModel signIn = new(Session, DemoTenant.ProfileName);

        await signIn.CheckCommand.ExecuteAsync(null);

        Assert.AreEqual((SignInState.Failed, SignInTone.Bad, "can't sign in", true), (signIn.State, signIn.Tone, signIn.Text, signIn.CanSignIn));
        Assert.AreEqual("Sign in to tenant nowhere to continue.", signIn.Detail);
        Assert.IsTrue(signIn.SignInCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task While_the_person_signs_in_the_wait_can_be_cancelled_and_the_sign_in_is_as_it_was()
    {
        credentials.Answer = TokenAnswer.NeedsPerson;
        credentials.Waits = new TaskCompletionSource();
        SignInViewModel signIn = new(Session, DemoTenant.ProfileName);
        await signIn.CheckCommand.ExecuteAsync(null);
        Assert.IsFalse(signIn.IsSigningIn);

        Task signingIn = signIn.SignInCommand.ExecuteAsync(null);

        Assert.AreEqual((SignInState.SigningIn, true, false), (signIn.State, signIn.IsSigningIn, signIn.CanSignIn));
        Assert.IsTrue(signIn.SignInCancelCommand.CanExecute(null));

        signIn.SignInCancelCommand.Execute(null);
        await signingIn;

        Assert.AreEqual((SignInState.SignedOut, false, true), (signIn.State, signIn.IsSigningIn, signIn.CanSignIn));
        Assert.AreEqual(TokenAnswer.NeedsPerson, credentials.Answer);
    }

    [TestMethod]
    public async Task Signing_out_forgets_the_sign_in()
    {
        SignInViewModel signIn = new(Session, DemoTenant.ProfileName);
        await signIn.CheckCommand.ExecuteAsync(null);

        await signIn.SignOutCommand.ExecuteAsync(null);

        Assert.AreEqual((SignInState.SignedOut, "signed out", true), (signIn.State, signIn.Text, signIn.CanSignIn));
    }

    [TestMethod]
    public async Task A_change_made_on_another_thread_reaches_the_page_on_its_own()
    {
        SynchronizationContext? before = SynchronizationContext.Current;
        QueuedContext page = new();
        SynchronizationContext.SetSynchronizationContext(page);
        try
        {
            SignInViewModel signIn = new(Session, DemoTenant.ProfileName);
            SynchronizationContext.SetSynchronizationContext(null);

            await Task.Run(() => Session.CheckAsync(CancellationToken.None));
            Assert.AreEqual(SignInState.NotChecked, signIn.State);

            page.RunAll();
            Assert.AreEqual(SignInState.SignedIn, signIn.State);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }
    }

    [TestMethod]
    [DataRow(SignInState.Checking, SignInTone.Busy, "checking")]
    [DataRow(SignInState.SigningIn, SignInTone.Busy, "signing in")]
    [DataRow(SignInState.SignedIn, SignInTone.Good, "")]
    [DataRow((SignInState)99, SignInTone.Quiet, "99")]
    public void Each_state_has_its_tone_and_words(SignInState state, SignInTone tone, string words) =>
        Assert.AreEqual((tone, words), SignInViewModel.Look(state));

    [TestMethod]
    public void The_failed_words_are_the_catalogues() =>
        Assert.AreEqual(AppTexts.ShellSignInFailed.Format(), SignInViewModel.Look(SignInState.Failed).Words);

    // Holds what is posted to it until told to run it, as a page's thread would.
    private sealed class QueuedContext : SynchronizationContext
    {
        private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> queued = new();

        public override void Post(SendOrPostCallback d, object? state) => queued.Enqueue((d, state));

        public void RunAll()
        {
            while (queued.TryDequeue(out (SendOrPostCallback Callback, object? State) item))
            {
                item.Callback(item.State);
            }
        }
    }
}
