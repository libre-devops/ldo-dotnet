using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

namespace LibreDevOps.Ldo.App.Expiry;

/// <summary>
/// One credential on the Expiry page, an app's secret or certificate or what a vault holds: when it
/// ends, how long that leaves, and where it stands against the window chosen.
/// </summary>
public sealed partial class ExpiryRowViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenFact.Format(new TextValue("label", NameText), new TextValue("value", EndsText));

    private const string Dash = "-";
    private readonly string searched;

    /// <summary>Makes the row for an app's secret or certificate.</summary>
    /// <param name="credential">The credential.</param>
    /// <param name="now">The time it was read, which days left count from.</param>
    /// <param name="zone">The time zone its times are shown in.</param>
    public ExpiryRowViewModel(AppCredential credential, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(credential);
        Ends = credential.Ends;
        SourceText = (credential.Owner == CredentialOwner.Application ? AppTexts.ExpirySourceApp : AppTexts.ExpirySourceEnterprise).Format();
        OwnerText = credential.OwnerName.Length > 0 ? credential.OwnerName : credential.AppId;
        KindText = (credential.Kind == AppCredentialKind.Secret ? AppTexts.ExpiryKindSecret : AppTexts.ExpiryKindCertificate).Format();
        NameText = credential.Name.Length > 0 ? credential.Name
            : credential.Hint.Length > 0 ? AppTexts.ExpiryHinted.Format(new TextValue("hint", credential.Hint))
            : Dash;
        EndsText = When(credential.Ends, zone);
        LeftText = Left(credential.DaysLeft(now));
        CopyValue = credential.AppId;
        Facts = Known(
        [
            new(AppTexts.ExpiryFactWhere.Format(), SourceText),
            new(AppTexts.ExpiryFactHeldBy.Format(), OwnerText),
            new(AppTexts.ExpiryFactKind.Format(), KindText),
            new(AppTexts.ExpiryFactName.Format(), NameText),
            new(AppTexts.ExpiryFactEnds.Format(), EndsText),
            new(AppTexts.ExpiryFactLeft.Format(), LeftText),
            new(AppTexts.ExpiryFactStarts.Format(), credential.Starts is null ? Dash : When(credential.Starts, zone)),
            new(AppTexts.ExpiryFactAppId.Format(), credential.AppId),
            new(AppTexts.ExpiryFactObjectId.Format(), credential.OwnerId),
            new(AppTexts.ExpiryFactKeyId.Format(), credential.KeyId),
        ]);
        searched = string.Join(' ', OwnerText, NameText, KindText, SourceText, credential.AppId);
    }

    /// <summary>Makes the row for a vault's secret, certificate or key.</summary>
    /// <param name="item">The item.</param>
    /// <param name="now">The time it was read, which days left count from.</param>
    /// <param name="zone">The time zone its times are shown in.</param>
    public ExpiryRowViewModel(VaultItem item, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        Ends = item.Expires;
        IsDisabled = item.Enabled is false;
        SourceText = AppTexts.ExpirySourceVault.Format();
        OwnerText = item.Vault;
        KindText = (item.Kind switch
        {
            VaultItemKind.Secret => AppTexts.ExpiryKindSecret,
            VaultItemKind.Certificate => AppTexts.ExpiryKindCertificate,
            VaultItemKind.Key => AppTexts.ExpiryKindKey,
            _ => AppTexts.ExpiryKindKey,
        }).Format();
        NameText = item.Name;
        EndsText = When(item.Expires, zone);
        LeftText = Left(item.DaysLeft(now));
        CopyValue = item.Id;
        Facts = Known(
        [
            new(AppTexts.ExpiryFactWhere.Format(), SourceText),
            new(AppTexts.ExpiryFactHeldBy.Format(), OwnerText),
            new(AppTexts.ExpiryFactKind.Format(), KindText),
            new(AppTexts.ExpiryFactName.Format(), NameText),
            new(AppTexts.ExpiryFactEnds.Format(), EndsText),
            new(AppTexts.ExpiryFactLeft.Format(), LeftText),
            new(AppTexts.ExpiryFactStarts.Format(), item.NotBefore is null ? Dash : When(item.NotBefore, zone)),
            new(AppTexts.ExpiryFactChanged.Format(), item.Updated is null ? Dash : When(item.Updated, zone)),
            new(AppTexts.ExpiryFactEnabled.Format(), item.Enabled is { } enabled ? (enabled ? AppTexts.ExpiryYes : AppTexts.ExpiryNo).Format() : Dash),
            new(AppTexts.ExpiryFactContent.Format(), item.ContentType),
            new(AppTexts.ExpiryFactIdentifier.Format(), item.Id),
        ]);
        searched = string.Join(' ', OwnerText, NameText, KindText, SourceText, item.ContentType);
    }

    /// <summary>When it ends; null when it never does.</summary>
    public DateTimeOffset? Ends { get; }

    /// <summary>Whether it is a vault item turned off.</summary>
    public bool IsDisabled { get; }

    /// <summary>Where it is: an app registration, an enterprise app or a Key Vault.</summary>
    public string SourceText { get; }

    /// <summary>The app or vault that holds it.</summary>
    public string OwnerText { get; }

    /// <summary>A secret, a certificate or a key.</summary>
    public string KindText { get; }

    /// <summary>Its name.</summary>
    public string NameText { get; }

    /// <summary>What is under its name: its kind, what holds it and where.</summary>
    public string CaptionText => string.Join(" · ", KindText, OwnerText, SourceText);

    /// <summary>When it ends, in the person's time.</summary>
    public string EndsText { get; }

    /// <summary>How long it has left, or how long ago it ended.</summary>
    public string LeftText { get; }

    /// <summary>What Copy id puts on the clipboard: an app's id, or a vault item's identifier.</summary>
    public string CopyValue { get; }

    /// <summary>All of it, for when it is chosen.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Where it stands against the window chosen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(StateKey), nameof(NeedsAttention))]
    public partial ExpiryState State { get; private set; } = ExpiryState.NoEnd;

    /// <summary>Its state in words.</summary>
    public string StateText => (State switch
    {
        ExpiryState.Ended => AppTexts.ExpiryStateEnded,
        ExpiryState.Ending => AppTexts.ExpiryStateEnding,
        ExpiryState.Fine => AppTexts.ExpiryStateFine,
        ExpiryState.NoEnd => AppTexts.ExpiryStateNoEnd,
        ExpiryState.Disabled => AppTexts.ExpiryStateDisabled,
        _ => AppTexts.ExpiryStateNoEnd,
    }).Format();

    /// <summary>Its state, for the view's colours: ENDED, ENDING, FINE, NOEND or DISABLED.</summary>
    public string StateKey => State switch
    {
        ExpiryState.Ended => "ENDED",
        ExpiryState.Ending => "ENDING",
        ExpiryState.Fine => "FINE",
        ExpiryState.NoEnd => "NOEND",
        ExpiryState.Disabled => "DISABLED",
        _ => "NOEND",
    };

    /// <summary>Whether it has ended or ends within the window, and is not turned off.</summary>
    public bool NeedsAttention => State is ExpiryState.Ended or ExpiryState.Ending;

    /// <summary>Sets where it stands against a window.</summary>
    /// <param name="now">The time it was read.</param>
    /// <param name="window">How far ahead counts as ending.</param>
    public void Judge(DateTimeOffset now, TimeSpan window) => State = Ends switch
    {
        _ when IsDisabled => ExpiryState.Disabled,
        null => ExpiryState.NoEnd,
        { } ends when ends < now => ExpiryState.Ended,
        { } ends when ends - now <= window => ExpiryState.Ending,
        _ => ExpiryState.Fine,
    };

    /// <summary>Whether a word typed is in its name, what holds it, its kind or where it is.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is.</returns>
    public bool Holds(string word) => searched.Contains(word, StringComparison.OrdinalIgnoreCase);

    private static string Left(int? days) => days switch
    {
        null => AppTexts.ExpiryNever.Format(),
        < 0 => AppTexts.ExpiryLeftAgo.FormatCount(-days.Value),
        0 => AppTexts.ExpiryLeftToday.Format(),
        _ => AppTexts.ExpiryLeftIn.FormatCount(days.Value),
    };

    private static string When(DateTimeOffset? time, TimeZoneInfo zone) => time is { } at
        ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
        : AppTexts.ExpiryNever.Format();

    // A fact with nothing to say is left out, so a short one reads short.
    private static List<DetailFact> Known(IEnumerable<DetailFact> facts) => [.. facts.Where(fact => fact.Value.Length > 0 && fact.Value != Dash)];
}
