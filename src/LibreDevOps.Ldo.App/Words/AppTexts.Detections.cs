using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Detections page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry DetectionsName = new("detections.name", "Detections");

    /// <summary>The page's prompt.</summary>
    public static readonly TextEntry DetectionsPrompt = new("detections.prompt", "$ ldo xdr detections list", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry DetectionsTitle = new("detections.title", "Custom detection rules");

    /// <summary>The page's introduction.</summary>
    public static readonly TextEntry DetectionsIntro = new("detections.intro", "Custom detection rules in Defender XDR, with each rule as YAML for the terraform-msgraph-xdr-custom-detection-rules module. This page is read-only.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteDetections = new("palette.detections", "Load custom detection rules");

    /// <summary>The read button.</summary>
    public static readonly TextEntry DetectionsRead = new("detections.read", "Load rules");

    /// <summary>The export button.</summary>
    public static readonly TextEntry DetectionsExport = new("detections.export", "Export as YAML...");

    /// <summary>The folder dialog's title.</summary>
    public static readonly TextEntry DetectionsExportTitle = new("detections.export.title", "Select export folder");

    /// <summary>Whether to keep each rule's id.</summary>
    public static readonly TextEntry DetectionsKeepIds = new("detections.keep.ids", "Include rule IDs (for terraform import)");

    /// <summary>Whether to overwrite files.</summary>
    public static readonly TextEntry DetectionsOverwrite = new("detections.overwrite", "Overwrite existing files");

    /// <summary>Before a read.</summary>
    public static readonly TextEntry DetectionsNotRead = new("detections.not.read", "Not loaded yet.");

    /// <summary>The filter's hint.</summary>
    public static readonly TextEntry DetectionsFilterHint = new("detections.filter.hint", "Filter by name, alert, tactic or query");

    /// <summary>The statuses' label.</summary>
    public static readonly TextEntry DetectionsStatusLabel = new("detections.status.label", "Status");

    /// <summary>Every status.</summary>
    public static readonly TextEntry DetectionsStatusAll = new("detections.status.all", "All");

    /// <summary>Enabled.</summary>
    public static readonly TextEntry DetectionsStatusEnabled = new("detections.status.enabled", "Enabled");

    /// <summary>Disabled.</summary>
    public static readonly TextEntry DetectionsStatusDisabled = new("detections.status.disabled", "Disabled");

    /// <summary>Turned off by Defender.</summary>
    public static readonly TextEntry DetectionsStatusAuto = new("detections.status.auto", "Auto-disabled");

    /// <summary>A rule Defender turned off, in its row, where the room is short.</summary>
    public static readonly TextEntry DetectionsStatusOff = new("detections.status.off", "Auto-disabled");

    /// <summary>How many rules, by status, and how many shown.</summary>
    public static readonly TextEntry DetectionsCount = new("detections.count", "{count} rule: {enabled} enabled, {disabled} disabled, {auto} auto-disabled. {shown} shown.", "{count} rules: {enabled} enabled, {disabled} disabled, {auto} auto-disabled. {shown} shown.");

    /// <summary>Rules Defender turned off.</summary>
    public static readonly TextEntry DetectionsAutoNote = new("detections.auto.note", "{count} rule was auto-disabled by Defender, usually after repeated query failures. Fix the query before you enable it again.", "{count} rules were auto-disabled by Defender, usually after repeated query failures. Fix each query before you enable the rule again.");

    /// <summary>The rail's mark.</summary>
    public static readonly TextEntry DetectionsMark = new("detections.mark", "{count} auto-disabled rule", "{count} auto-disabled rules");

    /// <summary>The rule column and fact.</summary>
    public static readonly TextEntry DetectionsRule = new("detections.rule", "Rule");

    /// <summary>The status column and fact.</summary>
    public static readonly TextEntry DetectionsStatus = new("detections.status", "Status");

    /// <summary>The schedule column and fact.</summary>
    public static readonly TextEntry DetectionsSchedule = new("detections.schedule", "Frequency");

    /// <summary>The severity column and fact.</summary>
    public static readonly TextEntry DetectionsSeverity = new("detections.severity", "Severity");

    /// <summary>The changed column and fact.</summary>
    public static readonly TextEntry DetectionsChanged = new("detections.changed", "Last modified");

    /// <summary>The id fact.</summary>
    public static readonly TextEntry DetectionsId = new("detections.id", "ID");

    /// <summary>The next run fact.</summary>
    public static readonly TextEntry DetectionsNextRun = new("detections.next.run", "Next run");

    /// <summary>The alert fact.</summary>
    public static readonly TextEntry DetectionsAlert = new("detections.alert", "Alert title");

    /// <summary>The tactics fact.</summary>
    public static readonly TextEntry DetectionsTactics = new("detections.tactics", "Tactics");

    /// <summary>The techniques fact.</summary>
    public static readonly TextEntry DetectionsTechniques = new("detections.techniques", "Techniques");

    /// <summary>The description fact.</summary>
    public static readonly TextEntry DetectionsDescription = new("detections.description", "Description");

    /// <summary>The created fact.</summary>
    public static readonly TextEntry DetectionsCreated = new("detections.created", "Created");

    /// <summary>When and by whom.</summary>
    public static readonly TextEntry DetectionsWhenBy = new("detections.when.by", "{when} by {who}");

    /// <summary>The query's label.</summary>
    public static readonly TextEntry DetectionsQuery = new("detections.query", "Query");

    /// <summary>The YAML's label.</summary>
    public static readonly TextEntry DetectionsYaml = new("detections.yaml", "Terraform YAML");

    /// <summary>What to review in the YAML.</summary>
    public static readonly TextEntry DetectionsReview = new("detections.review", "Review before committing");

    /// <summary>The copy query button.</summary>
    public static readonly TextEntry DetectionsCopyQuery = new("detections.copy.query", "Copy query");

    /// <summary>The open in hunting button.</summary>
    public static readonly TextEntry DetectionsOpenHunt = new("detections.open.hunt", "Open in Hunting");

    /// <summary>The copy YAML button.</summary>
    public static readonly TextEntry DetectionsCopyYaml = new("detections.copy.yaml", "Copy YAML");

    /// <summary>The save YAML button.</summary>
    public static readonly TextEntry DetectionsSaveYaml = new("detections.save.yaml", "Save YAML...");

    /// <summary>After the query is copied.</summary>
    public static readonly TextEntry DetectionsQueryCopied = new("detections.query.copied", "Query copied.");

    /// <summary>After the YAML is copied.</summary>
    public static readonly TextEntry DetectionsYamlCopied = new("detections.yaml.copied", "YAML copied.");

    /// <summary>After the YAML is saved.</summary>
    public static readonly TextEntry DetectionsYamlSaved = new("detections.yaml.saved", "YAML saved.");

    /// <summary>When the YAML could not be saved.</summary>
    public static readonly TextEntry DetectionsYamlNotSaved = new("detections.yaml.not.saved", "Couldn't save the YAML file. Choose another location.");

    /// <summary>The kind of file saved.</summary>
    public static readonly TextEntry DetectionsYamlKind = new("detections.yaml.kind", "YAML");

    /// <summary>What an export wrote.</summary>
    public static readonly TextEntry DetectionsWrote = new("detections.wrote", "Exported {written} of {count} rule to {folder}.", "Exported {written} of {count} rules to {folder}.");

    /// <summary>Files to review after an export.</summary>
    public static readonly TextEntry DetectionsToReview = new("detections.to.review", "{count} file has TODO(export) comments to review before committing.", "{count} files have TODO(export) comments to review before committing.");

    /// <summary>Files kept by an export.</summary>
    public static readonly TextEntry DetectionsKept = new("detections.kept", "Skipped {count} existing file. Select Overwrite existing files to replace it.", "Skipped {count} existing files. Select Overwrite existing files to replace them.");

    /// <summary>Files refused by an export.</summary>
    public static readonly TextEntry DetectionsRefused = new("detections.refused", "Skipped {count} file: its path is a link or points outside the export folder.", "Skipped {count} files: their paths are links or point outside the export folder.");

    /// <summary>An export that could not write.</summary>
    public static readonly TextEntry DetectionsExportFailed = new("detections.export.failed", "Couldn't export the rules to {folder}: {reason}");

    /// <summary>Continuous.</summary>
    public static readonly TextEntry DetectionsContinuous = new("detections.continuous", "Continuous (NRT)");
}
