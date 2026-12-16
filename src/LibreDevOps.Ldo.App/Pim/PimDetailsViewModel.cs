using System.Buffers;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>
/// The panel beside the PIM table for the row chosen: the role's facts and its PIM settings, read
/// when it is chosen, or a pending request's facts; and the record as the service sent it.
/// </summary>
public sealed partial class PimDetailsViewModel : ObservableObject
{
    private const string Dash = "-";
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(PimDetailsViewModel));

    private readonly ProfileSession session;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private readonly IDictionary<RoleKey, PimSettings> known;

    /// <summary>Makes the panel for a row.</summary>
    /// <param name="row">The row chosen.</param>
    /// <param name="asRequest">Whether to show its pending request rather than the role.</param>
    /// <param name="session">The profile's session, to read the settings with.</param>
    /// <param name="clock">Tells the time, and the person's time zone.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    /// <param name="known">The settings read already this session, shared by the page.</param>
    public PimDetailsViewModel(PimRoleRowViewModel row, bool asRequest, ProfileSession session, TimeProvider clock, Func<string, bool> copy, IDictionary<RoleKey, PimSettings> known)
    {
        ArgumentNullException.ThrowIfNull(row);
        Row = row;
        this.session = session ?? throw new ArgumentNullException(nameof(session));
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.copy = copy ?? throw new ArgumentNullException(nameof(copy));
        this.known = known ?? throw new ArgumentNullException(nameof(known));
        IsRequest = asRequest && row.Standing.Waiting is not null;
        Title = row.Standing.Name;
        KindText = row.Area switch
        {
            PimArea.Azure => AppTexts.PimDetailsKindAzure.Format(),
            PimArea.Entra => AppTexts.PimDetailsKindEntra.Format(),
            PimArea.Groups => AppTexts.PimDetailsKindGroups.Format(),
            _ => row.AreaText,
        };
        Heading = (IsRequest ? AppTexts.PimDetailsRequest : AppTexts.PimDetailsRole).Format();
        Facts = IsRequest ? RequestFacts(row.Standing.Waiting!) : RoleFacts(row.Standing);
        RawText = Raw(IsRequest ? row.Standing.Waiting!.Raw : (row.Standing.Active ?? row.Standing.Eligible)?.Raw);
        IsDirectoryWide = row.Area == PimArea.Entra && row.Place.StartsWith("/administrativeUnits/", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The row the panel is about.</summary>
    public PimRoleRowViewModel Row { get; }

    /// <summary>Whether the panel shows a pending request rather than the role.</summary>
    public bool IsRequest { get; }

    /// <summary>The role's name; for a group, which access to which group.</summary>
    public string Title { get; }

    /// <summary>The kind of role.</summary>
    public string KindText { get; }

    /// <summary>The heading over the facts: role or request.</summary>
    public string Heading { get; }

    /// <summary>The role's facts, or the request's.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Whether the panel shows the role's settings: never for a request.</summary>
    public bool ShowsSettings => !IsRequest;

    /// <summary>Whether the role is an Entra role at an administrative unit, whose settings are the directory's.</summary>
    public bool IsDirectoryWide { get; }

    /// <summary>The role's PIM settings, once read.</summary>
    public ObservableCollection<DetailFact> Settings { get; } = [];

    /// <summary>What Microsoft will check that the app cannot, once the settings are read.</summary>
    public ObservableCollection<string> Notes { get; } = [];

    /// <summary>Whether the settings are being read.</summary>
    [ObservableProperty]
    public partial bool IsReading { get; private set; }

    /// <summary>Why the settings could not be read, with what to do; or nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string ProblemText { get; private set; } = string.Empty;

    /// <summary>Whether the settings could not be read.</summary>
    public bool HasProblem => ProblemText.Length > 0;

    /// <summary>The record as the service sent it, indented.</summary>
    public string RawText { get; }

    /// <summary>Whether the record is shown.</summary>
    [ObservableProperty]
    public partial bool ShowRaw { get; set; }

    /// <summary>Whether the last copy worked, or nothing.</summary>
    [ObservableProperty]
    public partial string CopiedText { get; private set; } = string.Empty;

    /// <summary>Reads the role's settings, unless they were read already this session.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When the settings are shown, or why not.</returns>
    [RelayCommand]
    private async Task LoadSettingsAsync(CancellationToken cancellationToken)
    {
        if (IsRequest)
        {
            return;
        }

        if (!known.TryGetValue(Row.Key, out PimSettings? settings))
        {
            using RootSpan command = Spans.StartRoot("pim details");
            IsReading = true;
            ProblemText = string.Empty;
            try
            {
                SettingsRead read = await session.Pim.ReadSettingsAsync(Row.Standing, cancellationToken);
                if (read.Problem is { } problem)
                {
                    ProblemText = AppTexts.PimDetailsUnread.Format(new TextValue("problem", string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>())));
                    return;
                }

                settings = read.Settings!;
                known[Row.Key] = settings;
            }
            finally
            {
                IsReading = false;
            }
        }

        Show(settings);
    }

    [RelayCommand]
    private void CopyName() => Copied(copy(Title));

    [RelayCommand]
    private void CopyJson() => Copied(copy(RawText));

    private void Copied(bool done) => CopiedText = (done ? AppTexts.PimDetailsCopied : AppTexts.PimDetailsCopyFailed).Format();

    private void Show(PimSettings settings)
    {
        Settings.Clear();
        Settings.Add(new(AppTexts.PimDetailsLongest.Format(), Durations.Show(settings.MaxActivation)));
        Settings.Add(new(AppTexts.PimDetailsMfa.Format(), YesNo(settings.RequiresMfa)));
        Settings.Add(new(AppTexts.PimDetailsReason.Format(), YesNo(settings.RequiresReason)));
        Settings.Add(new(AppTexts.PimDetailsTicket.Format(), YesNo(settings.RequiresTicket)));
        Settings.Add(new(AppTexts.PimDetailsApproval.Format(), YesNo(settings.RequiresApproval)));
        Settings.Add(new(AppTexts.PimDetailsApprovers.Format(), settings.Approvers.Count > 0 ? string.Join(", ", settings.Approvers) : Dash));
        Settings.Add(new(AppTexts.PimDetailsContext.Format(), Text(settings.AuthenticationContext)));
        Settings.Add(new(AppTexts.PimDetailsEligibleExpiry.Format(), Durations.Show(settings.EligibleExpiry)));
        Settings.Add(new(AppTexts.PimDetailsActiveExpiry.Format(), Durations.Show(settings.ActiveExpiry)));
        Notes.Clear();
        foreach (string note in settings.NotesFor(Row.Standing.Name))
        {
            Notes.Add(note);
        }
    }

    private List<DetailFact> RoleFacts(Standing role)
    {
        PimAssignment? held = role.Active ?? role.Eligible;
        return
        [
            new(AppTexts.PimDetailsScope.Format(), Row.Scope),
            new(AppTexts.PimDetailsScopeId.Format(), Text(role.Place)),
            new(AppTexts.PimDetailsMembership.Format(), Text(held?.MemberType)),
            new(AppTexts.PimDetailsEligibleFrom.Format(), When(role.Eligible?.Starts)),
            new(AppTexts.PimDetailsEligibleUntil.Format(), role.Eligible is { } eligible ? Until(eligible.Ends) : Dash),
            new(AppTexts.PimDetailsActiveSince.Format(), When(role.Active?.Starts)),
            new(AppTexts.PimDetailsActiveUntil.Format(), role.Active is { } active ? Until(active.Ends) : Dash),
        ];
    }

    private List<DetailFact> RequestFacts(PimRequest request) =>
    [
        new(AppTexts.PimDetailsRoleName.Format(), Row.Role),
        new(AppTexts.PimDetailsScope.Format(), Row.Scope),
        new(AppTexts.PimDetailsAction.Format(), Text(request.Action)),
        new(AppTexts.PimDetailsStatus.Format(), Text(request.Status)),
        new(AppTexts.PimDetailsAsked.Format(), When(request.Created)),
        new(AppTexts.PimDetailsFor.Format(), Durations.Show(request.Duration)),
        new(AppTexts.PimDetailsStarts.Format(), When(request.Starts)),
        new(AppTexts.PimDetailsEnds.Format(), When(request.Ends)),
        new(AppTexts.PimDetailsReasonGiven.Format(), Text(request.Reason)),
        new(AppTexts.PimDetailsTicketGiven.Format(), Text(request.Ticket)),
        new(AppTexts.PimDetailsRequestId.Format(), Text(request.Id)),
    ];

    // A time in the person's own zone, to the minute.
    private string When(DateTimeOffset? time) =>
        time is { } at ? TimeZoneInfo.ConvertTime(at, clock.LocalTimeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Dash;

    private string Until(DateTimeOffset? ends) => ends is null ? AppTexts.PimDetailsNoEnd.Format() : When(ends);

    private static string YesNo(bool value) => (value ? AppTexts.PimDetailsYes : AppTexts.PimDetailsNo).Format();

    private static string Text(string? text) => string.IsNullOrWhiteSpace(text) ? Dash : text;

    // The record laid out for reading. Characters outside ASCII stay escaped: it is shown and copied, never run.
    private static string Raw(JsonElement? raw)
    {
        if (raw is not { ValueKind: not JsonValueKind.Undefined } record)
        {
            return "{}";
        }

        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            record.WriteTo(json);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
