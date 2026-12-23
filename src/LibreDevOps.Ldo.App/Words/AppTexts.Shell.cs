using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the frame round every page.</summary>
public static partial class AppTexts
{
    /// <summary>The app's short name, as the prompt in the header band shows it.</summary>
    public static readonly TextEntry ShellName = new("shell.name", "ldo", kind: TextKind.Label);

    /// <summary>The app's name, as the window's title bar and the taskbar show it, and the Microsoft Store lists it.</summary>
    public static readonly TextEntry ShellTitle = new("shell.title", "My SOC Shift", kind: TextKind.Label);

    /// <summary>The maker's name, beside the prompt.</summary>
    public static readonly TextEntry ShellBrand = new("shell.brand", "Libre DevOps");

    /// <summary>The (?) beside a page's title, which shows what the page is for.</summary>
    public static readonly TextEntry PageAbout = new("page.about", "What's this?", kind: TextKind.Label);

    /// <summary>The heading above the list of pages.</summary>
    public static readonly TextEntry ShellPages = new("shell.pages", "workspace", kind: TextKind.Label);

    /// <summary>What the search pill in the header band offers.</summary>
    public static readonly TextEntry ShellPalette = new("shell.palette", "Search commands");

    /// <summary>The keys that open the search.</summary>
    public static readonly TextEntry ShellPaletteKeys = new("shell.palette.keys", "Ctrl+K", kind: TextKind.Label);

    /// <summary>What a screen reader calls the Jira button in the header, which shows the Jira page.</summary>
    public static readonly TextEntry ShellJira = new("shell.jira", "Jira connection", kind: TextKind.Label);

    /// <summary>What a screen reader calls the profile button in the header, which opens the profiles.</summary>
    public static readonly TextEntry ShellProfile = new("shell.profile", "Profile and sign-in", kind: TextKind.Label);

    /// <summary>The badge in the header band in demo mode.</summary>
    public static readonly TextEntry ShellDemoBadge = new("shell.demo.badge", "demo", kind: TextKind.Label);

    /// <summary>The status bar's standing note in demo mode.</summary>
    public static readonly TextEntry ShellDemo = new("shell.demo", "Demo mode: sample tenant data. No requests are sent.");

    /// <summary>The app's name and version, at the end of the status bar.</summary>
    public static readonly TextEntry ShellVersion = new("shell.version", "My SOC Shift {version}", kind: TextKind.Label);

    /// <summary>A sign-in not looked at yet.</summary>
    public static readonly TextEntry ShellSignInNotChecked = new("shell.signin.not.checked", "not checked", kind: TextKind.Label);

    /// <summary>A sign-in being looked at.</summary>
    public static readonly TextEntry ShellSignInChecking = new("shell.signin.checking", "checking", kind: TextKind.Label);

    /// <summary>The person is signing in.</summary>
    public static readonly TextEntry ShellSignInSigningIn = new("shell.signin.signing.in", "signing in", kind: TextKind.Label);

    /// <summary>Not signed in.</summary>
    public static readonly TextEntry ShellSignInSignedOut = new("shell.signin.signed.out", "signed out", kind: TextKind.Label);

    /// <summary>Signed in before, and Entra ID wants the person again.</summary>
    public static readonly TextEntry ShellSignInLapsed = new("shell.signin.lapsed", "sign-in expired", kind: TextKind.Label);

    /// <summary>Signing in cannot work as things are.</summary>
    public static readonly TextEntry ShellSignInFailed = new("shell.signin.failed", "can't sign in", kind: TextKind.Label);

    /// <summary>Who is signed in, and to which tenant.</summary>
    public static readonly TextEntry ShellSignInAs = new("shell.signin.as", "Signed in to tenant {tenant} as {name}.");

    /// <summary>What a click on the sign-in does, when there is nothing more to say.</summary>
    public static readonly TextEntry ShellSignInCheck = new("shell.signin.check", "Click to check the sign-in again.");

    /// <summary>The button that signs in.</summary>
    public static readonly TextEntry ShellSignInAction = new("shell.signin.action", "Sign in");

    /// <summary>The button that stops waiting for a sign-in the person has not finished.</summary>
    public static readonly TextEntry ShellSignInCancel = new("shell.signin.cancel", "Cancel");

    /// <summary>What that button is, for a screen reader.</summary>
    public static readonly TextEntry ShellSignInCancelName = new("shell.signin.cancel.name", "Cancel sign-in");

    /// <summary>The name a screen reader gives the button that closes a note in the corner.</summary>
    public static readonly TextEntry ToastClose = new("toast.close", "Close notification");

    /// <summary>The button on a note that shows the page it is about.</summary>
    public static readonly TextEntry ToastOpen = new("toast.open", "Open");

    /// <summary>The button on a note that undoes what it tells of.</summary>
    public static readonly TextEntry ToastUndo = new("toast.undo", "Undo");
}
