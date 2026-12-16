using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Timeline page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry TimelineName = new("timeline.name", "Timeline");

    /// <summary>The page's prompt.</summary>
    public static readonly TextEntry TimelinePrompt = new("timeline.prompt", "$ ldo xdr timeline", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry TimelineTitle = new("timeline.title", "A device's timeline");

    /// <summary>The page's introduction.</summary>
    public static readonly TextEntry TimelineIntro = new("timeline.intro", "What a device did lately, newest first, from Advanced Hunting, which keeps 30 days. Each read is a hunt. Nothing here changes a device.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteTimeline = new("palette.timeline", "Read a device's timeline from Advanced Hunting");

    /// <summary>The device box's label.</summary>
    public static readonly TextEntry TimelineDeviceLabel = new("timeline.device.label", "Device");

    /// <summary>The device box's hint.</summary>
    public static readonly TextEntry TimelineDeviceHint = new("timeline.device.hint", "Its FQDN or host name");

    /// <summary>The window's label.</summary>
    public static readonly TextEntry TimelineWindowLabel = new("timeline.window.label", "In the last");

    /// <summary>An hour.</summary>
    public static readonly TextEntry TimelineWindowHour = new("timeline.window.hour", "hour");

    /// <summary>The kinds' label.</summary>
    public static readonly TextEntry TimelineKindsLabel = new("timeline.kinds.label", "Events");

    /// <summary>The read button.</summary>
    public static readonly TextEntry TimelineRead = new("timeline.read", "Read timeline");

    /// <summary>The filter's hint.</summary>
    public static readonly TextEntry TimelineFilterHint = new("timeline.filter.hint", "Filter by words in the events");

    /// <summary>Before a read.</summary>
    public static readonly TextEntry TimelineNotRead = new("timeline.not.read", "Type a device's name and read its timeline.");

    /// <summary>What was read and is shown.</summary>
    public static readonly TextEntry TimelineCount = new("timeline.count", "{count} event on {device} in the last {window}. {shown} shown.", "{count} events on {device} in the last {window}. {shown} shown.");

    /// <summary>The limit reached.</summary>
    public static readonly TextEntry TimelineTruncated = new("timeline.truncated", "Only the newest {limit} were read: choose a shorter window or fewer kinds to see further back.");

    /// <summary>A name devices share.</summary>
    public static readonly TextEntry TimelineShared = new("timeline.shared", "These come from {count} device with the name: {devices}.", "These come from {count} devices with the name, as a rebuilt device keeps its name and gets a new id: {devices}.");

    /// <summary>Kinds turned on since the read.</summary>
    public static readonly TextEntry TimelineReadAgain = new("timeline.read.again", "Read again to add {kinds}.");

    /// <summary>The time column and fact.</summary>
    public static readonly TextEntry TimelineTime = new("timeline.time", "Time");

    /// <summary>The kind column and fact.</summary>
    public static readonly TextEntry TimelineKindLabel = new("timeline.kind", "Kind");

    /// <summary>The action column and fact.</summary>
    public static readonly TextEntry TimelineAction = new("timeline.action", "Action");

    /// <summary>The detail column and fact.</summary>
    public static readonly TextEntry TimelineDetail = new("timeline.detail", "Detail");

    /// <summary>An alert's severity fact.</summary>
    public static readonly TextEntry TimelineFactSeverity = new("timeline.fact.severity", "Severity");

    /// <summary>An alert's title fact.</summary>
    public static readonly TextEntry TimelineFactTitle = new("timeline.fact.title", "Title");

    /// <summary>The account fact.</summary>
    public static readonly TextEntry TimelineFactAccount = new("timeline.fact.account", "Account");

    /// <summary>The process fact.</summary>
    public static readonly TextEntry TimelineFactProcess = new("timeline.fact.process", "Process");

    /// <summary>The device fact.</summary>
    public static readonly TextEntry TimelineFactDevice = new("timeline.fact.device", "Device");

    /// <summary>The device id fact.</summary>
    public static readonly TextEntry TimelineFactDeviceId = new("timeline.fact.device.id", "Device ID");

    /// <summary>An event's report id fact.</summary>
    public static readonly TextEntry TimelineFactReportId = new("timeline.fact.report.id", "Report ID");

    /// <summary>An alert's id fact.</summary>
    public static readonly TextEntry TimelineFactAlertId = new("timeline.fact.alert.id", "Alert ID");

    /// <summary>The copy button.</summary>
    public static readonly TextEntry TimelineCopyDetail = new("timeline.copy.detail", "Copy detail");

    /// <summary>The toast after copying.</summary>
    public static readonly TextEntry TimelineDetailCopied = new("timeline.detail.copied", "Event detail copied.");

    /// <summary>The Devices page's button.</summary>
    public static readonly TextEntry DevicesOpenTimeline = new("devices.open.timeline", "Timeline");

    /// <summary>A process event.</summary>
    public static readonly TextEntry TimelineKindProcess = new("timeline.kind.process", "Process");

    /// <summary>A network event.</summary>
    public static readonly TextEntry TimelineKindNetwork = new("timeline.kind.network", "Network");

    /// <summary>A file event.</summary>
    public static readonly TextEntry TimelineKindFile = new("timeline.kind.file", "File");

    /// <summary>A registry event.</summary>
    public static readonly TextEntry TimelineKindRegistry = new("timeline.kind.registry", "Registry");

    /// <summary>A logon event.</summary>
    public static readonly TextEntry TimelineKindLogon = new("timeline.kind.logon", "Logon");

    /// <summary>An image load.</summary>
    public static readonly TextEntry TimelineKindImageLoad = new("timeline.kind.image.load", "Image load");

    /// <summary>Another device event.</summary>
    public static readonly TextEntry TimelineKindOther = new("timeline.kind.other", "Other");

    /// <summary>An alert.</summary>
    public static readonly TextEntry TimelineKindAlert = new("timeline.kind.alert", "Alert");

    /// <summary>The processes chip.</summary>
    public static readonly TextEntry TimelineChipProcess = new("timeline.chip.process", "Processes");

    /// <summary>The network chip.</summary>
    public static readonly TextEntry TimelineChipNetwork = new("timeline.chip.network", "Network");

    /// <summary>The files chip.</summary>
    public static readonly TextEntry TimelineChipFile = new("timeline.chip.file", "Files");

    /// <summary>The registry chip.</summary>
    public static readonly TextEntry TimelineChipRegistry = new("timeline.chip.registry", "Registry");

    /// <summary>The logons chip.</summary>
    public static readonly TextEntry TimelineChipLogon = new("timeline.chip.logon", "Logons");

    /// <summary>The image loads chip.</summary>
    public static readonly TextEntry TimelineChipImageLoad = new("timeline.chip.image.load", "Image loads");

    /// <summary>The other events chip.</summary>
    public static readonly TextEntry TimelineChipOther = new("timeline.chip.other", "Other");

    /// <summary>The alerts chip.</summary>
    public static readonly TextEntry TimelineChipAlert = new("timeline.chip.alert", "Alerts");
}
