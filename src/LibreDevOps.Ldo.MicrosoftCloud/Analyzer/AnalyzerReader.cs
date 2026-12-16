using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Analyzer;

/// <summary>
/// Reads an MDE Client Analyzer result, as <c>ldo xdr analyzer</c> does: the zip it writes, the
/// folder it unpacks to, or the XML. Windows' analyzer writes <c>SystemInfoLogs\MDEClientAnalyzer.xml</c>
/// (root <c>MDEResults</c>), Linux's and macOS's <c>mde.xml</c> (root <c>mdatp</c>). Only that one
/// file is read, in memory, however large the zip: nothing is unpacked, so no name inside it can
/// reach the disk, and a file past <see cref="MostBytes"/> is refused rather than read. XML that
/// declares a document type is refused too: the analyzers never write one, and it is where entity
/// expansion attacks start. Everything is read here: nothing is sent anywhere.
/// </summary>
public static partial class AnalyzerReader
{
    /// <summary>The largest results XML read.</summary>
    public const int MostBytes = 16 * 1024 * 1024;

    private const string WindowsResult = "systeminfologs/mdeclientanalyzer.xml";
    private const string UnixResult = "mde.xml";
    private const string UnixCatalogue = "events.xml";

    // Windows' sections of device facts, as the analyzer names them, and as they are shown.
    private static readonly Dictionary<string, string> WindowsSections = new(StringComparer.Ordinal)
    {
        ["general"] = "General",
        ["devInfo"] = "Device",
        ["EDRCompInfo"] = "EDR",
        ["MDEDevConfig"] = "Configuration",
        ["AVCompInfo"] = "Antivirus",
    };

    /// <summary>The result at a path: a zip, the folder it unpacks to, or its XML.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The report.</returns>
    /// <exception cref="InputException">It is not a result, or cannot be read.</exception>
    public static AnalyzerReport Read(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        try
        {
            if (Directory.Exists(path))
            {
                return FromFolder(path);
            }

            byte[] start = new byte[4];
            using (FileStream file = File.OpenRead(path))
            {
                if (file.Length > 4 && file.Read(start, 0, 4) == 4 && start[0] == 'P' && start[1] == 'K')
                {
                    file.Position = 0;
                    return FromZip(file, Path.GetFileName(path));
                }
            }

            return Parse(Capped(File.ReadAllBytes(path), Path.GetFileName(path)), Path.GetFileName(path));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new InputException(CloudTexts.AnalyzerUnreadable.With(new TextValue("source", Path.GetFileName(path)), new TextValue("reason", error.Message)));
        }
    }

    /// <summary>A report from the results XML itself.</summary>
    /// <param name="data">The XML.</param>
    /// <param name="source">Where it came from, for the report and its errors.</param>
    /// <param name="catalogue">Linux's events.xml, when the result carries one, for the checks' own names and guidance.</param>
    /// <returns>The report.</returns>
    /// <exception cref="InputException">It is not a result.</exception>
    public static AnalyzerReport Parse(byte[] data, string source, byte[]? catalogue = null)
    {
        XElement root = Xml(data, source);
        return root.Name.LocalName switch
        {
            "MDEResults" => Windows(root, source),
            "mdatp" => Unix(root, source, Catalogue(catalogue, source)),
            _ => throw new InputException(
                CloudTexts.AnalyzerNotResult.With(new TextValue("source", source), new TextValue("root", root.Name.LocalName)),
                CloudTexts.AnalyzerNotResultHint.With()),
        };
    }

    /// <summary>The analyzer's HTML snippets as text: a link as "words (url)", markup dropped, each line's spaces closed up.</summary>
    /// <param name="text">The snippet.</param>
    /// <returns>The text.</returns>
    public static string Plain(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string linked = Link().Replace(text, match => $"{Tag().Replace(match.Groups[2].Value, string.Empty).Trim()} ({match.Groups[1].Value})");
        string bare = WebUtility.HtmlDecode(Tag().Replace(Break().Replace(linked, "\n"), string.Empty));
        IEnumerable<string> lines = bare.ReplaceLineEndings("\n").Split('\n')
            .Select(line => string.Join(' ', line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .Where(line => line.Length > 0);
        return string.Join('\n', lines);
    }

    private static AnalyzerReport FromZip(Stream file, string source)
    {
        using ZipArchive archive = new(file, ZipArchiveMode.Read);

        // Windows' zips name their files with backslashes.
        Dictionary<string, ZipArchiveEntry> members = new(StringComparer.Ordinal);
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            members.TryAdd(entry.FullName.Replace('\\', '/').ToUpperInvariant(), entry);
        }

        if (Member(members, WindowsResult) is { } windows)
        {
            return Parse(ReadMember(windows, source), source);
        }

        ZipArchiveEntry unix = Member(members, UnixResult)
            ?? throw new InputException(CloudTexts.AnalyzerNoResult.With(new TextValue("source", source)), CloudTexts.AnalyzerNoResultHint.With());
        byte[]? events = Member(members, UnixCatalogue) is { } catalogue ? ReadMember(catalogue, source) : null;
        return Parse(ReadMember(unix, source), source, events);
    }

    private static ZipArchiveEntry? Member(Dictionary<string, ZipArchiveEntry> members, string wanted)
    {
        string upper = wanted.ToUpperInvariant();
        return members.FirstOrDefault(member => member.Key == upper || member.Key.EndsWith("/" + upper, StringComparison.Ordinal)).Value;
    }

    // Reads one byte past the cap rather than trust the size the zip's header gives.
    private static byte[] ReadMember(ZipArchiveEntry entry, string source)
    {
        using Stream stream = entry.Open();
        using MemoryStream read = new();
        byte[] buffer = new byte[81920];
        int got;
        while (read.Length <= MostBytes && (got = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, MostBytes + 1 - read.Length))) > 0)
        {
            read.Write(buffer, 0, got);
        }

        return Capped(read.ToArray(), source);
    }

    private static AnalyzerReport FromFolder(string folder)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        EnumerationOptions everywhere = new() { RecurseSubdirectories = true, MatchCasing = MatchCasing.CaseInsensitive };
        foreach (string pattern in new[] { "MDEClientAnalyzer.xml", UnixResult })
        {
            string? found = Directory.EnumerateFiles(folder, pattern, everywhere).Order(StringComparer.Ordinal).FirstOrDefault();
            if (found is not null)
            {
                string? catalogue = pattern == UnixResult ? Directory.EnumerateFiles(folder, UnixCatalogue, everywhere).Order(StringComparer.Ordinal).FirstOrDefault() : null;
                byte[]? events = catalogue is null ? null : Capped(File.ReadAllBytes(catalogue), name);
                return Parse(Capped(File.ReadAllBytes(found), name), name, events);
            }
        }

        throw new InputException(CloudTexts.AnalyzerNoResult.With(new TextValue("source", name)), CloudTexts.AnalyzerNoResultHint.With());
    }

    private static byte[] Capped(byte[] data, string source) =>
        data.Length > MostBytes
            ? throw new InputException(CloudTexts.AnalyzerTooLarge.With(new TextValue("source", source), new TextValue("most", MostBytes / (1024 * 1024))))
            : data;

    private static bool DeclaresAType(byte[] data)
    {
        ReadOnlySpan<byte> bytes = data;
        return bytes.IndexOf("<!DOCTYPE"u8) >= 0 || bytes.IndexOf("<!ENTITY"u8) >= 0;
    }

    // The XML parsed, refused when it declares a document type; and with no document type, no
    // entity can be declared to expand, and nothing is fetched.
    private static XElement Xml(byte[] data, string source)
    {
        if (DeclaresAType(data))
        {
            throw new InputException(CloudTexts.AnalyzerDocumentType.With(new TextValue("source", source)));
        }

        XmlReaderSettings settings = new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MostBytes };
        try
        {
            using MemoryStream stream = new(data);
            using XmlReader reader = XmlReader.Create(stream, settings);
            return XDocument.Load(reader).Root ?? throw new XmlException("No root element.");
        }
        catch (XmlException error)
        {
            throw new InputException(CloudTexts.AnalyzerNotXml.With(new TextValue("source", source), new TextValue("reason", error.Message)));
        }
    }

    private static AnalyzerReport Windows(XElement root, string source)
    {
        List<AnalyzerFact> facts = [.. root.Elements().Where(section => section.Name.LocalName != "events").SelectMany(WindowsFacts)];
        IEnumerable<AnalyzerFinding> findings = root.Elements("events").Elements("event").Select(WindowsFinding);
        return Identified(new AnalyzerReport(source, "windows", string.Empty, facts, WorstFirst(findings)), "Device Host Name");
    }

    private static IEnumerable<AnalyzerFact> WindowsFacts(XElement section)
    {
        string label = WindowsSections.GetValueOrDefault(section.Name.LocalName, section.Name.LocalName);
        foreach (XElement item in section.Elements())
        {
            string named = (string?)item.Attribute("displayName") is { Length: > 0 } shown ? shown : item.Name.LocalName;
            string name = named.Trim().TrimEnd(':').Trim();
            yield return new AnalyzerFact(label, name, Text(item.Element("value")), Text(item.Element("alert")));
        }
    }

    private static AnalyzerFinding WindowsFinding(XElement found)
    {
        // As the CLI: a severity in small letters, and one not given is informational.
        string written = Lower(Text(found.Element("severity")));
        string severity = written.Length > 0 ? written : "informational";
        return new AnalyzerFinding(
            (string?)found.Attribute("id") ?? string.Empty,
            severity,
            Text(found.Element("category")),
            Text(found.Element("check")),
            Plain(Text(found.Element("checkresult"))),
            Plain(Text(found.Element("guidance"))));
    }

    private static AnalyzerReport Unix(XElement root, string source, Dictionary<string, (string Name, string Guidance)> catalogue)
    {
        List<AnalyzerFact> facts = [.. UnixFacts(root.Element("general"), "General"), .. UnixFacts(root.Element("device_info"), "Device")];
        string family = facts.FirstOrDefault(fact => fact.Name == "OS Family")?.Value ?? string.Empty;
        string platform = family == "Darwin" ? "macos" : "linux";
        IEnumerable<AnalyzerFinding> findings = root.Elements("events").Elements("event")
            .Select(found => UnixFinding((string?)found.Attribute("id") ?? string.Empty, platform, catalogue));
        return Identified(new AnalyzerReport(source, platform, string.Empty, facts, WorstFirst(findings)), "Host Name");
    }

    private static IEnumerable<AnalyzerFact> UnixFacts(XElement? section, string label) =>
        section?.Elements().Select(item => new AnalyzerFact(label, (string?)item.Attribute("display_name") ?? Capitalised(item.Name.LocalName.Replace('_', ' ')), Text(item))) ?? [];

    // As Python's str.capitalize: the first letter in capitals, the rest in small letters.
    private static string Capitalised(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + Lower(text[1..]);

    private static string Lower(string text)
    {
        StringBuilder lower = new(text.Length);
        foreach (char letter in text)
        {
            lower.Append(char.IsUpper(letter) ? char.ToLowerInvariant(letter) : letter);
        }

        return lower.ToString();
    }

    private static AnalyzerFinding UnixFinding(string id, string platform, Dictionary<string, (string Name, string Guidance)> catalogue)
    {
        (_, string severity, string category, string check, string result) = AnalyzerCatalogue.Describe(id);
        (string named, string guidance) = catalogue.GetValueOrDefault(id, (string.Empty, string.Empty));
        if (guidance.Length == 0 && severity != "informational")
        {
            guidance = AnalyzerCatalogue.GuidanceFor(platform, category);
        }

        return new AnalyzerFinding(id, severity, category, named.Length > 0 ? named : check, result, guidance);
    }

    // Linux's own events.xml: each id's check name and guidance.
    private static Dictionary<string, (string Name, string Guidance)> Catalogue(byte[]? data, string source)
    {
        Dictionary<string, (string, string)> entries = new(StringComparer.Ordinal);
        if (data is null || data.Length == 0 || DeclaresAType(data))
        {
            return entries;
        }

        foreach (XElement found in Xml(data, source).Elements("event"))
        {
            entries[(string?)found.Attribute("id") ?? string.Empty] = (Text(found.Element("check_name")), Plain(Text(found.Element("tsg"))));
        }

        return entries;
    }

    // Errors, then warnings, then the rest, each in the order the analyzer wrote them.
    private static List<AnalyzerFinding> WorstFirst(IEnumerable<AnalyzerFinding> findings) => [.. findings.OrderBy(finding => finding.Rank)];

    private static AnalyzerReport Identified(AnalyzerReport report, string host)
    {
        string named = report.Fact(host);
        string runAt = report.Fact("Script RunTime");
        return report with
        {
            Host = named.Length > 0 ? named : report.Fact("Device Name"),
            AnalyzerVersion = report.Fact("Script Version"),
            RunAt = runAt.Length > 0 ? runAt : report.Fact("Script run time"),
        };
    }

    private static string Text(XElement? element) => element?.Value.Trim() ?? string.Empty;

    [GeneratedRegex("""<a\b[^>]*?href=['"]([^'"]+)['"][^>]*>(.*?)</a>""", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Link();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex Break();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();
}
