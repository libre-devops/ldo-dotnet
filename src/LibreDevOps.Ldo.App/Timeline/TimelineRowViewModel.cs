using System.Globalization;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Timeline;

/// <summary>One event on the Timeline page, and the rest of it for when it is chosen.</summary>
public sealed class TimelineRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenEvent.Format(new TextValue("time", TimeText), new TextValue("kind", KindText), new TextValue("action", Action));

    private const string Dash = "-";
    private readonly string searched;

    /// <summary>Makes the row.</summary>
    /// <param name="found">The event.</param>
    /// <param name="zone">The time zone its time is shown in.</param>
    public TimelineRowViewModel(TimelineEvent found, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(found);
        Event = found;
        KindKey = found.Kind.ToUpperInvariant();
        KindText = TimelineWords.Kind(found.Kind);
        TimeText = found.Time is { } at ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : Dash;
        Action = Or(found.Action);
        Detail = Or(found.Detail);
        Caption = string.Join(" · ", new[] { found.Account, found.Process }.Where(part => part.Length > 0));
        bool alert = found.Kind == TimelineKind.Alert.Key;
        Facts =
        [
            new(AppTexts.TimelineTime.Format(), TimeText),
            new(AppTexts.TimelineKindLabel.Format(), KindText),
            new((alert ? AppTexts.TimelineFactSeverity : AppTexts.TimelineAction).Format(), Action),
            new((alert ? AppTexts.TimelineFactTitle : AppTexts.TimelineDetail).Format(), Detail),
            new(AppTexts.TimelineFactAccount.Format(), Or(found.Account)),
            new(AppTexts.TimelineFactProcess.Format(), Or(found.Process)),
            new(AppTexts.TimelineFactDevice.Format(), Or(found.DeviceName)),
            new(AppTexts.TimelineFactDeviceId.Format(), Or(found.DeviceId)),
            new((alert ? AppTexts.TimelineFactAlertId : AppTexts.TimelineFactReportId).Format(), Or(found.Id)),
        ];
        searched = string.Join(' ', found.Action, found.Detail, found.Account, found.Process, found.Id, KindText);
    }

    /// <summary>The event.</summary>
    public TimelineEvent Event { get; }

    /// <summary>Its kind in capitals, for the view's colours: PROCESS, NETWORK, ALERT and so on.</summary>
    public string KindKey { get; }

    /// <summary>Its kind in words.</summary>
    public string KindText { get; }

    /// <summary>When it happened, in local time.</summary>
    public string TimeText { get; }

    /// <summary>Its ActionType, or an alert's severity.</summary>
    public string Action { get; }

    /// <summary>What a person reads first: a command line, a connection, a path, an alert's title.</summary>
    public string Detail { get; }

    /// <summary>The account and process behind it.</summary>
    public string Caption { get; }

    /// <summary>The rest of it, for when it is chosen.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Whether a word typed is in its action, detail, account, process, id or kind.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is.</returns>
    public bool Holds(string word) => searched.Contains(word, StringComparison.OrdinalIgnoreCase);

    private static string Or(string value) => value.Length > 0 ? value : Dash;
}

/// <summary>A timeline's kinds in words.</summary>
internal static class TimelineWords
{
    public static string Kind(string kind) => kind.ToUpperInvariant() switch
    {
        "PROCESS" => AppTexts.TimelineKindProcess.Format(),
        "NETWORK" => AppTexts.TimelineKindNetwork.Format(),
        "FILE" => AppTexts.TimelineKindFile.Format(),
        "REGISTRY" => AppTexts.TimelineKindRegistry.Format(),
        "LOGON" => AppTexts.TimelineKindLogon.Format(),
        "IMAGE-LOAD" => AppTexts.TimelineKindImageLoad.Format(),
        "OTHER" => AppTexts.TimelineKindOther.Format(),
        "ALERT" => AppTexts.TimelineKindAlert.Format(),
        _ => kind,
    };

    public static string Chip(TimelineKind kind) => kind.Key switch
    {
        "process" => AppTexts.TimelineChipProcess.Format(),
        "network" => AppTexts.TimelineChipNetwork.Format(),
        "file" => AppTexts.TimelineChipFile.Format(),
        "registry" => AppTexts.TimelineChipRegistry.Format(),
        "logon" => AppTexts.TimelineChipLogon.Format(),
        "image-load" => AppTexts.TimelineChipImageLoad.Format(),
        "other" => AppTexts.TimelineChipOther.Format(),
        _ => AppTexts.TimelineChipAlert.Format(),
    };
}
