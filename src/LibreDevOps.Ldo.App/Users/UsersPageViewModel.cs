using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;

namespace LibreDevOps.Ldo.App.Users;

/// <summary>
/// The Users page: someone in Entra ID looked up by their user principal name, object id or
/// display name, with their account, the groups they are in (as <c>ldo entra user-groups</c>
/// lists them, marked direct or through another group), the directory roles they hold or can
/// activate (as <c>user-roles</c>), and their sign-ins over a window (as <c>sign-ins</c>). Each
/// part is read on its own, so a part that cannot be read, such as sign-ins in a tenant without
/// Entra ID P1, says why while the rest shows. It only reads.
/// </summary>
public sealed partial class UsersPageViewModel : PageViewModel, IPaletteActions
{
    /// <summary>The most sign-ins read at once.</summary>
    public const int MostSignIns = 200;

    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(UsersPageViewModel));
    private readonly EntraUserReader reader;
    private readonly TimeProvider clock;
    private CancellationTokenSource? signInReads;

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    public UsersPageViewModel(ProfileSession session, TimeProvider clock)
        : base("users", AppTexts.UsersName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        reader = session.EntraUsers;
        this.clock = clock;
        Windows = Choice.Siblings(
            new Choice(1, "24h") { IsChosen = true },
            new Choice(7, "7d"),
            new Choice(30, "30d"));
        StatusText = AppTexts.UsersNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteUsers.Format(), Name, this, null),
    ];

    /// <summary>Who to look up.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LookUpCommand))]
    public partial string Query { get; set; } = string.Empty;

    /// <summary>Who was found, or what to do.</summary>
    [ObservableProperty]
    public partial string StatusText { get; private set; }

    /// <summary>The person found, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUser))]
    public partial EntraUser? User { get; private set; }

    /// <summary>Whether someone was found.</summary>
    public bool HasUser => User is not null;

    /// <summary>Their account's facts.</summary>
    public ObservableCollection<DetailFact> Facts { get; } = [];

    /// <summary>Whether their account cannot sign in.</summary>
    [ObservableProperty]
    public partial bool IsDisabled { get; private set; }

    /// <summary>Whether someone is being looked up.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why they could not be looked up, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Their groups.</summary>
    public ObservableCollection<UserGroupRow> Groups { get; } = [];

    /// <summary>How many groups, or why they could not be read.</summary>
    [ObservableProperty]
    public partial string GroupsText { get; private set; } = string.Empty;

    /// <summary>Their roles, those held now first.</summary>
    public ObservableCollection<UserRoleRow> Roles { get; } = [];

    /// <summary>How many roles, or why they could not be read.</summary>
    [ObservableProperty]
    public partial string RolesText { get; private set; } = string.Empty;

    /// <summary>Why eligibility could not be read, or empty.</summary>
    [ObservableProperty]
    public partial string RolesNote { get; private set; } = string.Empty;

    /// <summary>How far back sign-ins are read, in days.</summary>
    public IReadOnlyList<Choice> Windows { get; }

    /// <summary>Whether only failed sign-ins are read.</summary>
    [ObservableProperty]
    public partial bool FailuresOnly { get; private set; }

    /// <summary>Their sign-ins, the newest first.</summary>
    public ObservableCollection<SignInRow> SignIns { get; } = [];

    /// <summary>How many sign-ins, or why they could not be read.</summary>
    [ObservableProperty]
    public partial string SignInsText { get; private set; } = string.Empty;

    /// <summary>Looks the person up, then reads their groups, roles and sign-ins side by side.</summary>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand(CanExecute = nameof(CanLookUp))]
    private async Task LookUpAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("entra user-groups");
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            EntraUser found = await reader.FindAsync(Query, cancellationToken);
            Show(found);
            await Task.WhenAll(
                ReadMembershipsAsync(found, cancellationToken),
                ReadNewestSignInsAsync(found, cancellationToken));
        }
        catch (LdoException error)
        {
            WarningText = Said(error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private bool CanLookUp() => Query.Trim().Length > 0;

    [RelayCommand]
    private Task ChooseWindowAsync(Choice? choice)
    {
        if (choice is null || choice.IsChosen)
        {
            choice?.IsChosen = true;
            return Task.CompletedTask;
        }

        foreach (Choice window in Windows)
        {
            window.IsChosen = ReferenceEquals(window, choice);
        }

        return User is { } user ? ReadNewestSignInsAsync(user, CancellationToken.None) : Task.CompletedTask;
    }

    [RelayCommand]
    private Task ToggleFailuresAsync()
    {
        FailuresOnly = !FailuresOnly;
        return User is { } user ? ReadNewestSignInsAsync(user, CancellationToken.None) : Task.CompletedTask;
    }

    // Reads the sign-ins, giving up on any earlier read still going, so a new window or filter
    // is never overwritten by the answer to an old one.
    private async Task ReadNewestSignInsAsync(EntraUser user, CancellationToken cancellationToken)
    {
        using CancellationTokenSource reads = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (Interlocked.Exchange(ref signInReads, reads) is { } earlier)
        {
            try
            {
                await earlier.CancelAsync();
            }
            catch (ObjectDisposedException)
            {
                // It finished and was put away between the two lines: there is nothing to stop.
            }
        }

        try
        {
            await ReadSignInsAsync(user, reads.Token);
        }
        finally
        {
            _ = Interlocked.CompareExchange(ref signInReads, null, reads);
        }
    }

    private static TextEntry AccountState(bool? enabled)
    {
        if (enabled is null)
        {
            return AppTexts.UsersUnknown;
        }

        return enabled.Value ? AppTexts.UsersEnabled : AppTexts.UsersDisabled;
    }

    private void Show(EntraUser user)
    {
        User = user;
        IsDisabled = user.Enabled is false;
        StatusText = AppTexts.UsersFound.Format(new TextValue("name", user.Name), new TextValue("principal", user.PrincipalName));
        Facts.Clear();
        Facts.Add(new DetailFact(AppTexts.UsersObjectId.Format(), user.Id));
        Facts.Add(new DetailFact(AppTexts.UsersAccount.Format(), AccountState(user.Enabled).Format()));
        Facts.Add(new DetailFact(AppTexts.UsersType.Format(), user.UserType.Length > 0 ? user.UserType : AppTexts.UsersUnknown.Format()));
        Facts.Add(new DetailFact(AppTexts.UsersSource.Format(), (user.Synced is true ? AppTexts.UsersSynced : AppTexts.UsersCloud).Format()));
        if (user.Mail.Length > 0)
        {
            Facts.Add(new DetailFact(AppTexts.UsersMail.Format(), user.Mail));
        }

        Groups.Clear();
        Roles.Clear();
        SignIns.Clear();
        GroupsText = RolesText = RolesNote = SignInsText = string.Empty;
        Mark = IsDisabled ? PageMark.Attention : PageMark.None;
        MarkText = IsDisabled ? AppTexts.UsersDisabled.Format() : string.Empty;
    }

    // Groups and roles held now come from one read; eligibility from another, which needs PIM.
    private async Task ReadMembershipsAsync(EntraUser user, CancellationToken cancellationToken)
    {
        UserMemberships memberships;
        try
        {
            memberships = await reader.MembershipsAsync(user, cancellationToken);
        }
        catch (LdoException error)
        {
            GroupsText = RolesText = Said(error);
            return;
        }

        foreach (UserGroup group in memberships.Groups)
        {
            Groups.Add(UserGroupRow.From(group));
        }

        GroupsText = AppTexts.UsersGroupsCount.FormatCount(Groups.Count, new TextValue("direct", memberships.Groups.Count(group => group.IsDirect)));
        IReadOnlyList<UserRole> eligible = [];
        try
        {
            eligible = await reader.EligibleRolesAsync(user, cancellationToken);
        }
        catch (LdoException error)
        {
            RolesNote = AppTexts.UsersEligibleUnread.Format(new TextValue("problem", Said(error)));
        }

        TimeZoneInfo zone = clock.LocalTimeZone;
        foreach (UserRole role in memberships.ActiveRoles.Concat(eligible))
        {
            Roles.Add(UserRoleRow.From(role, zone));
        }

        RolesText = Roles.Count == 0 && RolesNote.Length == 0
            ? AppTexts.UsersNoRoles.Format()
            : AppTexts.UsersRolesCount.Format(new TextValue("active", memberships.ActiveRoles.Count), new TextValue("eligible", eligible.Count));
    }

    private async Task ReadSignInsAsync(EntraUser user, CancellationToken cancellationToken)
    {
        Choice window = Windows.First(choice => choice.IsChosen);
        IReadOnlyList<SignInEvent> events;
        try
        {
            events = await reader.SignInsAsync(user, clock.GetUtcNow().AddDays(-window.Value), FailuresOnly, MostSignIns, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (LdoException error)
        {
            SignIns.Clear();
            SignInsText = Said(error);
            return;
        }

        SignIns.Clear();
        TimeZoneInfo zone = clock.LocalTimeZone;
        foreach (SignInEvent signIn in events)
        {
            SignIns.Add(SignInRow.From(signIn, zone));
        }

        TextValue[] values = [new("window", window.Text), new("failed", events.Count(signIn => !signIn.Succeeded))];
        SignInsText = events.Count >= MostSignIns
            ? AppTexts.UsersSignInsMost.Format([new TextValue("count", events.Count), .. values])
            : AppTexts.UsersSignInsCount.FormatCount(events.Count, values);
    }

    private static string Said(LdoException error)
    {
        Problem problem = Problem.From(error);
        return string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
    }
}
