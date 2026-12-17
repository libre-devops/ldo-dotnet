using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Analyzer;

namespace LibreDevOps.Ldo.App.Analyzer;

/// <summary>One device's analyzer result, as the page lists it: its name, platform, where it came from, and what it found.</summary>
public sealed class AnalyzerDeviceViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Host;

    /// <summary>Makes the device from its result.</summary>
    /// <param name="report">The result.</param>
    /// <param name="path">Where it was read from, which tells one result from another.</param>
    public AnalyzerDeviceViewModel(AnalyzerReport report, string path)
    {
        ArgumentNullException.ThrowIfNull(report);
        Report = report;
        Path = path;
        Host = AnalyzerWords.Host(report);
        FromText = AppTexts.AnalyzerDeviceFrom.Format(new TextValue("platform", AnalyzerWords.Platform(report.Platform)), new TextValue("source", report.Source));
        RunText = report.RunAt.Length > 0 || report.AnalyzerVersion.Length > 0
            ? AppTexts.AnalyzerDeviceRun.Format(new TextValue("when", Or(report.RunAt)), new TextValue("version", Or(report.AnalyzerVersion)))
            : string.Empty;
        Errors = report.Count("error");
        Warnings = report.Count("warning");
        ErrorsText = AppTexts.AnalyzerErrors.FormatCount(Errors);
        WarningsText = AppTexts.AnalyzerWarnings.FormatCount(Warnings);
        InformationalText = AppTexts.AnalyzerInformational.FormatCount(report.Count("informational"));
    }

    /// <summary>The result.</summary>
    public AnalyzerReport Report { get; }

    /// <summary>Where it was read from.</summary>
    public string Path { get; }

    /// <summary>The device's name.</summary>
    public string Host { get; }

    /// <summary>Its platform and where its result came from.</summary>
    public string FromText { get; }

    /// <summary>When the analyzer ran and its version, or empty.</summary>
    public string RunText { get; }

    /// <summary>How many errors it found.</summary>
    public int Errors { get; }

    /// <summary>How many warnings it found.</summary>
    public int Warnings { get; }

    /// <summary>Whether it found an error.</summary>
    public bool HasErrors => Errors > 0;

    /// <summary>Whether it found a warning.</summary>
    public bool HasWarnings => Warnings > 0;

    /// <summary>Its errors, counted.</summary>
    public string ErrorsText { get; }

    /// <summary>Its warnings, counted.</summary>
    public string WarningsText { get; }

    /// <summary>Its informational findings, counted.</summary>
    public string InformationalText { get; }

    private static string Or(string text) => text.Length > 0 ? text : "-";
}

/// <summary>One finding, as the page lists it, with the rest of it to show when chosen.</summary>
public sealed class AnalyzerFindingRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenFinding.Format(new TextValue("severity", SeverityText), new TextValue("check", Check));

    /// <summary>Makes the row.</summary>
    /// <param name="host">The device's name.</param>
    /// <param name="finding">The finding.</param>
    public AnalyzerFindingRowViewModel(string host, AnalyzerFinding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);
        Host = host;
        Finding = finding;
        SeverityKey = finding.Severity switch
        {
            "error" => "ERROR",
            "warning" => "WARNING",
            _ => "INFO",
        };
        SeverityText = AnalyzerWords.Severity(finding.Severity);
        ResultLine = OneLine(finding.Result);
        Facts =
        [
            new DetailFact(AppTexts.AnalyzerHost.Format(), host),
            new DetailFact(AppTexts.AnalyzerSeverity.Format(), SeverityText),
            new DetailFact(AppTexts.AnalyzerCategory.Format(), finding.Category),
            new DetailFact(AppTexts.AnalyzerCheck.Format(), finding.Check),
            new DetailFact(AppTexts.AnalyzerId.Format(), finding.Id),
        ];
        GuidanceText = finding.Guidance.Length > 0 ? finding.Guidance : AppTexts.AnalyzerNoGuidance.Format();
    }

    /// <summary>The device's name.</summary>
    public string Host { get; }

    /// <summary>The finding.</summary>
    public AnalyzerFinding Finding { get; }

    /// <summary>ERROR, WARNING or INFO, for the view's badge.</summary>
    public string SeverityKey { get; }

    /// <summary>The severity, in words.</summary>
    public string SeverityText { get; }

    /// <summary>The finding's category.</summary>
    public string Category => Finding.Category;

    /// <summary>The check.</summary>
    public string Check => Finding.Check;

    /// <summary>What it found, on one line.</summary>
    public string ResultLine { get; }

    /// <summary>What it found, in full.</summary>
    public string Result => Finding.Result;

    /// <summary>What to do about it, or that the analyzer said nothing.</summary>
    public string GuidanceText { get; }

    /// <summary>The finding's facts.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>The finding as text to paste: its device, severity, check, what it found and what to do.</summary>
    public string AsText => string.Join(
        '\n',
        new[] { $"{Host}: {SeverityText}, {Category}, {Check} ({Finding.Id})", Result, Finding.Guidance }.Where(line => line.Length > 0));

    /// <summary>Whether a word typed is in it, whatever its case.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it holds it.</returns>
    public bool Holds(string word) =>
        new[] { Host, SeverityText, Category, Check, Finding.Id, Result, Finding.Guidance }.Any(text => text.Contains(word, StringComparison.OrdinalIgnoreCase));

    // A row is one line; the details keep the analyzer's own line breaks.
    private static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>One fact a device's analyzer recorded, as the page lists it.</summary>
/// <param name="Host">The device's name.</param>
/// <param name="Fact">The fact.</param>
public sealed record AnalyzerFactRowViewModel(string Host, AnalyzerFact Fact)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenFact.Format(new TextValue("label", Fact.Name), new TextValue("value", Fact.Value));

    /// <summary>Its section.</summary>
    public string Section => Fact.Section;

    /// <summary>What it is.</summary>
    public string Name => Fact.Name;

    /// <summary>Its value.</summary>
    public string Value => Fact.Value;

    /// <summary>The analyzer's judgement of it, or empty.</summary>
    public string Alert => Fact.Alert;

    /// <summary>Whether the analyzer judged it high, for the view's colour.</summary>
    public bool IsHigh => string.Equals(Fact.Alert, "High", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a word typed is in it, whatever its case.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it holds it.</returns>
    public bool Holds(string word) =>
        new[] { Host, Section, Name, Value, Alert }.Any(text => text.Contains(word, StringComparison.OrdinalIgnoreCase));
}

/// <summary>The analyzer's words, as the page shows them.</summary>
public static class AnalyzerWords
{
    /// <summary>A platform in words.</summary>
    /// <param name="platform">windows, linux or macos.</param>
    /// <returns>The words.</returns>
    public static string Platform(string platform) => platform switch
    {
        "windows" => AppTexts.AnalyzerWindows.Format(),
        "macos" => AppTexts.AnalyzerMac.Format(),
        _ => AppTexts.AnalyzerLinux.Format(),
    };

    /// <summary>A severity in words.</summary>
    /// <param name="severity">error, warning or informational.</param>
    /// <returns>The words.</returns>
    public static string Severity(string severity) => severity switch
    {
        "error" => AppTexts.AnalyzerError.Format(),
        "warning" => AppTexts.AnalyzerWarning.Format(),
        "informational" => AppTexts.AnalyzerInfo.Format(),
        _ => severity,
    };

    /// <summary>A result's device, or that it was not named.</summary>
    /// <param name="report">The result.</param>
    /// <returns>The device's name.</returns>
    public static string Host(AnalyzerReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return report.Host.Length > 0 ? report.Host : AppTexts.AnalyzerUnknownHost.Format();
    }
}
