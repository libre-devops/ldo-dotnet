using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

namespace LibreDevOps.Ldo.App.Expiry;

/// <summary>
/// The Expiry page: the secrets and certificates on the tenant's app registrations (and its
/// enterprise apps when asked), as <c>ldo entra app-credentials</c> lists them, with the secrets,
/// certificates and keys in the vaults named, as <c>ldo keyvault expiry</c> does, soonest to end
/// first. A vault that cannot be read is said, and the rest are shown. It reads dates only.
/// </summary>
public sealed partial class ExpiryPageViewModel : PageViewModel, IPaletteActions, IFollowsStep
{
    /// <summary>The window used when every credential is shown, as the other ldo tools use.</summary>
    public static readonly TimeSpan UsualWindow = TimeSpan.FromDays(30);

    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(ExpiryPageViewModel));
    private static readonly char[] Separators = [',', ';', ' ', '\t', '\r', '\n'];
    private readonly AppCredentialReader apps;
    private readonly KeyVaultReader vaults;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private List<ExpiryRowViewModel> all = [];
    private DateTimeOffset readAt;

    /// <summary>Makes the page for a profile, with the vaults its settings name.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public ExpiryPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy)
        : base("expiry", AppTexts.ExpiryName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        apps = session.AppCredentials;
        vaults = session.KeyVaults;
        this.clock = clock;
        this.copy = copy;
        Windows = Choice.Siblings(
            new Choice(7, AppTexts.ExpiryWithin.FormatCount(7)),
            new Choice(30, AppTexts.ExpiryWithin.FormatCount(30)) { IsChosen = true },
            new Choice(90, AppTexts.ExpiryWithin.FormatCount(90)),
            new Choice(0, AppTexts.ExpiryAll.Format()));
        VaultsText = string.Join(", ", session.Profile.Vaults);
        CountText = AppTexts.ExpiryNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteExpiry.Format(), Name, this, ReadCommand),
    ];

    /// <summary>How far ahead counts as ending; All shows every credential.</summary>
    public IReadOnlyList<Choice> Windows { get; }

    /// <summary>The vaults to read, by name or address, separated by commas.</summary>
    [ObservableProperty]
    public partial string VaultsText { get; set; }

    /// <summary>Whether service principals (enterprise apps) are read too, for their SAML signing certificates.</summary>
    [ObservableProperty]
    public partial bool IncludeServicePrincipals { get; set; }

    /// <summary>Words every credential shown must hold.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>The credentials shown, soonest to end first.</summary>
    public ObservableCollection<ExpiryRowViewModel> Rows { get; } = [];

    /// <summary>Whether there are credentials to show.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>The credential chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial ExpiryRowViewModel? Selected { get; private set; }

    /// <summary>Whether a credential is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>How many were read, ended and ending, and shown.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether the credentials are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>What could not be read, a line for each, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether something could not be read.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Reads the apps' credentials and the vaults named, at once; what cannot be read is said beside the rest.</summary>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand]
    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("credential expiry");
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            string[] named = VaultsText.Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            Task<(IReadOnlyList<AppCredential> Credentials, LdoException? Error)> appRead = AppsAsync(cancellationToken);
            Task<VaultItems> vaultRead = vaults.ReadAsync(named, KeyVaultReader.AllKinds, cancellationToken);
            await Task.WhenAll(appRead, vaultRead);
            (IReadOnlyList<AppCredential> credentials, LdoException? appError) = await appRead;
            VaultItems items = await vaultRead;
            List<string> warnings = [];
            if (appError is not null)
            {
                warnings.Add(AppTexts.ExpiryAppsFailed.Format(new TextValue("problem", Said(appError))));
            }

            warnings.AddRange(items.Failed.Select(failure => AppTexts.ExpiryVaultFailed.Format(new TextValue("vault", failure.Vault), new TextValue("problem", Said(failure.Error)))));
            readAt = clock.GetUtcNow();
            all =
            [
                .. credentials.Select(credential => new ExpiryRowViewModel(credential, readAt, clock.LocalTimeZone))
                    .Concat(items.Items.Select(item => new ExpiryRowViewModel(item, readAt, clock.LocalTimeZone)))
                    .OrderBy(row => row.Ends ?? DateTimeOffset.MaxValue)
                    .ThenBy(row => row.OwnerText, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(row => row.NameText, StringComparer.OrdinalIgnoreCase),
            ];
            WarningText = string.Join(Environment.NewLine, warnings);
            Show();
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ChooseWindow(Choice? choice)
    {
        if (choice is null || choice.IsChosen)
        {
            choice?.IsChosen = true;
            return;
        }

        foreach (Choice window in Windows)
        {
            window.IsChosen = ReferenceEquals(window, choice);
        }

        Show();
    }

    /// <summary>Chooses a credential to see all of it, or closes it when chosen again.</summary>
    /// <param name="row">The credential.</param>
    [RelayCommand]
    private void Choose(ExpiryRowViewModel? row) => Selected = ReferenceEquals(row, Selected) ? null : row;

    /// <summary>Puts the chosen credential's app id, or a vault item's identifier, on the clipboard.</summary>
    [RelayCommand]
    private void CopyId()
    {
        if (Selected is { } row)
        {
            Toast(copy(row.CopyValue)
                ? new ToastEventArgs(AppTexts.ExpiryCopied.Format(), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    partial void OnFilterTextChanged(string value) => Show();

    /// <inheritdoc />
    public void Follow(RunbookStep origin)
    {
        if (origin is not ExpiryStep expiry)
        {
            return;
        }

        // The narrowest window that holds the step's days, or All past the widest.
        Choice within = Windows.FirstOrDefault(choice => choice.Value >= expiry.Days) ?? Windows.Single(choice => choice.Value == 0);
        foreach (Choice window in Windows)
        {
            window.IsChosen = ReferenceEquals(window, within);
        }

        IncludeServicePrincipals = expiry.ServicePrincipals;
        VaultsText = string.Join(", ", expiry.Vaults);
        FilterText = string.Empty;
        ReadCommand.Execute(null);
    }

    private static string Said(LdoException error)
    {
        Problem problem = Problem.From(error);
        return string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
    }

    // The apps' credentials, or why they could not be read, so a refusal there never hides the vaults.
    private async Task<(IReadOnlyList<AppCredential> Credentials, LdoException? Error)> AppsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await apps.CredentialsAsync(IncludeServicePrincipals, cancellationToken).ConfigureAwait(false), null);
        }
        catch (LdoException error)
        {
            return ([], error);
        }
    }

    // Shows what was read through the window and the words typed; the chosen one stays chosen if shown.
    private void Show()
    {
        int days = Windows.First(choice => choice.IsChosen).Value;
        TimeSpan window = days > 0 ? TimeSpan.FromDays(days) : UsualWindow;
        string[] words = FilterText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (ExpiryRowViewModel row in all)
        {
            row.Judge(readAt, window);
        }

        Rows.Clear();
        foreach (ExpiryRowViewModel row in all.Where(row => (days == 0 || row.NeedsAttention) && words.All(row.Holds)))
        {
            Rows.Add(row);
        }

        if (Selected is { } chosen && !Rows.Contains(chosen))
        {
            Selected = null;
        }

        HasRows = Rows.Count > 0;
        string within = AppTexts.ExpiryWithin.FormatCount((int)window.TotalDays);
        int ended = all.Count(row => row.State == ExpiryState.Ended);
        int ending = all.Count(row => row.State == ExpiryState.Ending);
        CountText = AppTexts.ExpiryCount.FormatCount(
            all.Count,
            new TextValue("ended", ended),
            new TextValue("soon", ending),
            new TextValue("window", within),
            new TextValue("shown", Rows.Count));
        Mark = ended + ending > 0 ? PageMark.Attention : PageMark.None;
        MarkText = ended + ending > 0 ? AppTexts.ExpiryMark.FormatCount(ended + ending, new TextValue("window", within)) : string.Empty;
    }
}
