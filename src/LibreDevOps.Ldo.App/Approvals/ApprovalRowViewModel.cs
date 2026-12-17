using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Approvals;

/// <summary>One request waiting on the person to approve it, as the table shows it.</summary>
public sealed partial class ApprovalRowViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Spoken;

    /// <summary>Who asked, and for what, as a screen reader says them.</summary>
    public string Spoken => AppTexts.SpokenApproval.Format(new TextValue("who", Who), new TextValue("role", Role), new TextValue("scope", Scope));

    /// <summary>What a screen reader says for its tick, so that each line's sounds different.</summary>
    public string TickName => AppTexts.SpokenTick.Format(new TextValue("item", Spoken));

    private const string Dash = "-";

    /// <summary>Makes the row.</summary>
    /// <param name="request">The request as read.</param>
    /// <param name="now">The moment to count how long ago it was asked from.</param>
    /// <param name="zone">The person's time zone, for the times in the details.</param>
    public ApprovalRowViewModel(PimRequest request, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(request);
        Request = request;
        Who = request.PrincipalName.Length > 0 ? request.PrincipalName : request.PrincipalId;
        Role = PimRoleRowViewModel.RoleName(request.Key.Area, request.Role);
        Scope = PimRoleRowViewModel.ScopeName(request.Key.Area, request.Scope);
        AreaText = PimRoleRowViewModel.AreaName(request.Key.Area);
        ForText = Durations.Show(request.Duration);
        AskedText = Ago(request.Created, now);
        Facts =
        [
            new(AppTexts.ApprovalsDetailsWho.Format(), Who),
            new(AppTexts.ApprovalsDetailsWhoId.Format(), Text(request.PrincipalId)),
            new(AppTexts.PimDetailsRoleName.Format(), Role),
            new(AppTexts.PimDetailsScope.Format(), Scope),
            new(AppTexts.ApprovalsDetailsArea.Format(), AreaText),
            new(AppTexts.PimDetailsAction.Format(), Text(request.Action)),
            new(AppTexts.PimDetailsAsked.Format(), When(request.Created, zone)),
            new(AppTexts.PimDetailsFor.Format(), ForText),
            new(AppTexts.PimDetailsStarts.Format(), When(request.Starts, zone)),
            new(AppTexts.PimDetailsReasonGiven.Format(), Text(request.Reason)),
            new(AppTexts.PimDetailsTicketGiven.Format(), Text(request.Ticket)),
            new(AppTexts.PimDetailsRequestId.Format(), Text(request.Id)),
        ];
    }

    /// <summary>The request as read.</summary>
    public PimRequest Request { get; }

    /// <summary>Who asked: their name, or their id when it could not be read.</summary>
    public string Who { get; }

    /// <summary>The role asked for.</summary>
    public string Role { get; }

    /// <summary>Where it would apply.</summary>
    public string Scope { get; }

    /// <summary>The area's name.</summary>
    public string AreaText { get; }

    /// <summary>How long it asks for.</summary>
    public string ForText { get; }

    /// <summary>How long ago it was asked.</summary>
    public string AskedText { get; }

    /// <summary>Whether the row is ticked, to be decided with the others ticked.</summary>
    [ObservableProperty]
    public partial bool IsTicked { get; set; }

    /// <summary>Everything it asked for, for the details panel.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Whether a word typed is in the row, case ignored.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is.</returns>
    public bool Holds(string word) =>
        new[] { Who, Role, Scope, AreaText, Request.Reason, Request.Ticket }.Any(text => text.Contains(word, StringComparison.OrdinalIgnoreCase));

    /// <summary>How long ago a moment was, in words: "35 min ago".</summary>
    /// <param name="asked">The moment, or null.</param>
    /// <param name="now">Now.</param>
    /// <returns>The words, or a dash for no moment.</returns>
    internal static string Ago(DateTimeOffset? asked, DateTimeOffset now)
    {
        if (asked is not { } at)
        {
            return Dash;
        }

        int minutes = Math.Max(0, (int)(now - at).TotalMinutes);
        return minutes switch
        {
            < 60 => AppTexts.ApprovalsAskedMinutes.Format(new TextValue("minutes", minutes)),
            < 60 * 24 => AppTexts.ApprovalsAskedHours.Format(new TextValue("hours", minutes / 60), new TextValue("minutes", minutes % 60)),
            _ => AppTexts.ApprovalsAskedDays.Format(new TextValue("days", minutes / (60 * 24))),
        };
    }

    private static string When(DateTimeOffset? time, TimeZoneInfo zone) =>
        time is { } at ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Dash;

    private static string Text(string text) => string.IsNullOrWhiteSpace(text) ? Dash : text;
}
