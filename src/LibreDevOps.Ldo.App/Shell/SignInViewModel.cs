using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>How the sign-in looks at a glance: the colour of its dot.</summary>
public enum SignInTone
{
    /// <summary>Not looked at.</summary>
    Quiet,

    /// <summary>Being looked at, or the person is signing in.</summary>
    Busy,

    /// <summary>Signed in.</summary>
    Good,

    /// <summary>The person has to sign in.</summary>
    Attention,

    /// <summary>Signing in cannot work as things are.</summary>
    Bad,
}

/// <summary>
/// The header's sign-in: which profile, who is signed in or what stands in the way, and the
/// buttons that check it again and sign in. It signs in only when the person asks.
/// </summary>
public sealed partial class SignInViewModel : ObservableObject
{
    private readonly ProfileSignIn signIn;
    private readonly SynchronizationContext? context;

    /// <summary>Makes it over a profile's sign-in, showing the sign-in as last seen.</summary>
    /// <param name="signIn">The profile's sign-in.</param>
    /// <param name="profileName">The profile's name.</param>
    public SignInViewModel(ProfileSignIn signIn, string profileName)
    {
        ArgumentNullException.ThrowIfNull(signIn);
        this.signIn = signIn;
        ProfileName = profileName;
        Text = string.Empty;
        Detail = string.Empty;

        // The sign-in says it changed on whichever thread changed it; the page is told on its own.
        context = SynchronizationContext.Current;
        signIn.StatusChanged += OnStatusChanged;
        Show(signIn.Status);
    }

    /// <summary>The profile's name.</summary>
    public string ProfileName { get; }

    /// <summary>Where the sign-in stands.</summary>
    [ObservableProperty]
    public partial SignInState State { get; private set; }

    /// <summary>The colour of its dot.</summary>
    [ObservableProperty]
    public partial SignInTone Tone { get; private set; }

    /// <summary>Who is signed in, or where the sign-in stands, in a few words.</summary>
    [ObservableProperty]
    public partial string Text { get; private set; }

    /// <summary>More: the tenant and who, or what is wrong and what to do.</summary>
    [ObservableProperty]
    public partial string Detail { get; private set; }

    /// <summary>Whether the person can sign in now.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial bool CanSignIn { get; private set; }

    /// <summary>Tone and words for a sign-in state.</summary>
    /// <param name="state">The state.</param>
    /// <returns>Its tone and words.</returns>
    public static (SignInTone Tone, string Words) Look(SignInState state) => state switch
    {
        SignInState.NotChecked => (SignInTone.Quiet, AppTexts.ShellSignInNotChecked.Format()),
        SignInState.Checking => (SignInTone.Busy, AppTexts.ShellSignInChecking.Format()),
        SignInState.SigningIn => (SignInTone.Busy, AppTexts.ShellSignInSigningIn.Format()),
        SignInState.SignedIn => (SignInTone.Good, string.Empty),
        SignInState.SignedOut => (SignInTone.Attention, AppTexts.ShellSignInSignedOut.Format()),
        SignInState.Lapsed => (SignInTone.Attention, AppTexts.ShellSignInLapsed.Format()),
        SignInState.Failed => (SignInTone.Bad, AppTexts.ShellSignInFailed.Format()),
        _ => (SignInTone.Quiet, state.ToString()),
    };

    private void OnStatusChanged(object? sender, EventArgs e)
    {
        if (context is null || SynchronizationContext.Current == context)
        {
            Show(signIn.Status);
        }
        else
        {
            // Post queues the update and returns at once, so it cannot deadlock; the app has no
            // JoinableTaskFactory to switch with.
#pragma warning disable VSTHRD001
            context.Post(_ => Show(signIn.Status), null);
#pragma warning restore VSTHRD001
        }
    }

    private void Show(SignInStatus status)
    {
        (SignInTone tone, string words) = Look(status.State);
        State = status.State;
        Tone = tone;
        Text = status.Who is { } who ? who.Name ?? who.ObjectId : words;
        Detail = DetailOf(status);
        CanSignIn = status.State is SignInState.SignedOut or SignInState.Lapsed;
    }

    private static string DetailOf(SignInStatus status) => status switch
    {
        { Problem: { } problem } => string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()),
        { Who: { } who } => AppTexts.ShellSignInAs.Format(new TextValue("tenant", who.TenantId), new TextValue("name", who.Name ?? who.ObjectId)),
        _ => AppTexts.ShellSignInCheck.Format(),
    };

    [RelayCommand]
    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await signIn.CheckAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A check stopped leaves the sign-in as it was.
        }
    }

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private async Task SignInAsync(CancellationToken cancellationToken)
    {
        try
        {
            await signIn.SignInAsync(null, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The person gave up: the sign-in is as it was.
        }
    }

    [RelayCommand]
    private async Task SignOutAsync(CancellationToken cancellationToken)
    {
        try
        {
            await signIn.SignOutAsync(cancellationToken);
        }
        catch (LdoException)
        {
            // The status says signed out whatever the credential said: its tokens are gone.
        }
    }
}
