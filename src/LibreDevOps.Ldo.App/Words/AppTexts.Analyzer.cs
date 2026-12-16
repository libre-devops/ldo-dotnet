using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Analyzer page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry AnalyzerName = new("analyzer.name", "Client analyzer");

    /// <summary>The page's prompt.</summary>
    public static readonly TextEntry AnalyzerPrompt = new("analyzer.prompt", "$ ldo xdr analyzer", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry AnalyzerTitle = new("analyzer.title", "What MDE Client Analyzer found");

    /// <summary>The page's introduction.</summary>
    public static readonly TextEntry AnalyzerIntro = new("analyzer.intro", "Open the result zips the analyzer wrote on Windows, Linux or macOS, or drop them here. They are read on this computer: nothing is sent.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteAnalyzer = new("palette.analyzer", "Read MDE Client Analyzer results");

    /// <summary>The open button.</summary>
    public static readonly TextEntry AnalyzerOpen = new("analyzer.open", "Open results");

    /// <summary>The clear button.</summary>
    public static readonly TextEntry AnalyzerClear = new("analyzer.clear", "Clear");

    /// <summary>The open dialog's title.</summary>
    public static readonly TextEntry AnalyzerPickTitle = new("analyzer.pick.title", "Open MDE Client Analyzer results");

    /// <summary>The open dialog's kind of file.</summary>
    public static readonly TextEntry AnalyzerPickKind = new("analyzer.pick.kind", "Analyzer results");

    /// <summary>Before anything is open.</summary>
    public static readonly TextEntry AnalyzerNothing = new("analyzer.nothing", "Open the results the analyzer wrote, or drop them here.");

    /// <summary>The view's label.</summary>
    public static readonly TextEntry AnalyzerViewLabel = new("analyzer.view.label", "Show");

    /// <summary>The findings view.</summary>
    public static readonly TextEntry AnalyzerViewFindings = new("analyzer.view.findings", "Findings");

    /// <summary>The facts view.</summary>
    public static readonly TextEntry AnalyzerViewFacts = new("analyzer.view.facts", "Facts");

    /// <summary>The severities' label.</summary>
    public static readonly TextEntry AnalyzerSeverityLabel = new("analyzer.severity.label", "At least");

    /// <summary>Every severity.</summary>
    public static readonly TextEntry AnalyzerSeverityAll = new("analyzer.severity.all", "All");

    /// <summary>Errors and warnings.</summary>
    public static readonly TextEntry AnalyzerSeverityWarnings = new("analyzer.severity.warnings", "Warnings");

    /// <summary>Errors only.</summary>
    public static readonly TextEntry AnalyzerSeverityErrors = new("analyzer.severity.errors", "Errors");

    /// <summary>The filter's hint.</summary>
    public static readonly TextEntry AnalyzerFilterHint = new("analyzer.filter.hint", "Filter by words in a finding or fact");

    /// <summary>The devices' heading.</summary>
    public static readonly TextEntry AnalyzerDevices = new("analyzer.devices", "Devices");

    /// <summary>A device's platform and where its result came from.</summary>
    public static readonly TextEntry AnalyzerDeviceFrom = new("analyzer.device.from", "{platform}, {source}");

    /// <summary>When the analyzer ran, and its version.</summary>
    public static readonly TextEntry AnalyzerDeviceRun = new("analyzer.device.run", "Ran {when}, analyzer {version}");

    /// <summary>A device with no name.</summary>
    public static readonly TextEntry AnalyzerUnknownHost = new("analyzer.unknown.host", "unknown host");

    /// <summary>Errors.</summary>
    public static readonly TextEntry AnalyzerErrors = new("analyzer.errors", "{count} error", "{count} errors");

    /// <summary>Warnings.</summary>
    public static readonly TextEntry AnalyzerWarnings = new("analyzer.warnings", "{count} warning", "{count} warnings");

    /// <summary>Informational findings.</summary>
    public static readonly TextEntry AnalyzerInformational = new("analyzer.informational", "{count} informational");

    /// <summary>How many devices, and what they found, and how many findings are shown.</summary>
    public static readonly TextEntry AnalyzerCount = new("analyzer.count", "{count} device: {errors} errors, {warnings} warnings. {shown} shown.", "{count} devices: {errors} errors, {warnings} warnings. {shown} shown.");

    /// <summary>A result that could not be read.</summary>
    public static readonly TextEntry AnalyzerUnreadable = new("analyzer.not.opened", "Not opened: {problem}");

    /// <summary>The rail's mark.</summary>
    public static readonly TextEntry AnalyzerMark = new("analyzer.mark", "{count} device has errors or warnings", "{count} devices have errors or warnings");

    /// <summary>The device column and fact.</summary>
    public static readonly TextEntry AnalyzerHost = new("analyzer.host", "Device");

    /// <summary>The severity column and fact.</summary>
    public static readonly TextEntry AnalyzerSeverity = new("analyzer.severity", "Severity");

    /// <summary>The category column and fact.</summary>
    public static readonly TextEntry AnalyzerCategory = new("analyzer.category", "Category");

    /// <summary>The check column and fact.</summary>
    public static readonly TextEntry AnalyzerCheck = new("analyzer.check", "Check");

    /// <summary>The result column.</summary>
    public static readonly TextEntry AnalyzerResult = new("analyzer.result", "Result");

    /// <summary>The id fact.</summary>
    public static readonly TextEntry AnalyzerId = new("analyzer.id", "ID");

    /// <summary>The section column.</summary>
    public static readonly TextEntry AnalyzerSection = new("analyzer.section", "Section");

    /// <summary>The fact column.</summary>
    public static readonly TextEntry AnalyzerFact = new("analyzer.fact", "Fact");

    /// <summary>The value column.</summary>
    public static readonly TextEntry AnalyzerValue = new("analyzer.value", "Value");

    /// <summary>The analyzer's judgement column.</summary>
    public static readonly TextEntry AnalyzerAlert = new("analyzer.alert", "Alert");

    /// <summary>The finding's result, in full.</summary>
    public static readonly TextEntry AnalyzerFound = new("analyzer.found", "What it found");

    /// <summary>The finding's guidance.</summary>
    public static readonly TextEntry AnalyzerGuidance = new("analyzer.guidance", "What to do");

    /// <summary>No guidance.</summary>
    public static readonly TextEntry AnalyzerNoGuidance = new("analyzer.no.guidance", "The analyzer gave no guidance for this.");

    /// <summary>The copy button.</summary>
    public static readonly TextEntry AnalyzerCopy = new("analyzer.copy", "Copy finding");

    /// <summary>After the finding is copied.</summary>
    public static readonly TextEntry AnalyzerCopied = new("analyzer.copied", "Finding copied.");

    /// <summary>Windows.</summary>
    public static readonly TextEntry AnalyzerWindows = new("analyzer.windows", "Windows");

    /// <summary>Linux.</summary>
    public static readonly TextEntry AnalyzerLinux = new("analyzer.linux", "Linux");

    /// <summary>macOS.</summary>
    public static readonly TextEntry AnalyzerMac = new("analyzer.mac", "macOS");

    /// <summary>An error.</summary>
    public static readonly TextEntry AnalyzerError = new("analyzer.error", "Error");

    /// <summary>A warning.</summary>
    public static readonly TextEntry AnalyzerWarning = new("analyzer.warning", "Warning");

    /// <summary>Informational.</summary>
    public static readonly TextEntry AnalyzerInfo = new("analyzer.info", "Info");
}
