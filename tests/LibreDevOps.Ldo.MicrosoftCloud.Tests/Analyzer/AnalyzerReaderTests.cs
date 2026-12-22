using System.IO.Compression;
using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Analyzer;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Analyzer;

/// <summary>The cases ldo-cli's reader is tested with, on the same made-up results.</summary>
[TestClass]
public sealed class AnalyzerReaderTests : IDisposable
{
    // The analyzer writes its guidance as HTML inside the XML's text, so it arrives escaped.
    private const string WindowsXml = """
        <?xml version="1.0" encoding="utf-8"?>
        <MDEResults>
          <general>
            <psLanguageMode displayName="PowerShell Language mode: ">
              <value>FullLanguage</value>
            </psLanguageMode>
            <scriptVersion displayName="Script Version: "><value>01Jul2026</value></scriptVersion>
            <scriptRunTime displayName="Script RunTime: "><value>09/27/2026 00:29:59</value></scriptRunTime>
          </general>
          <devInfo>
            <deviceName displayName="Device Host Name"><value>web01</value></deviceName>
            <osName displayName="Device Operating System"><value>Windows Server 2022</value></osName>
          </devInfo>
          <EDRCompInfo>
            <senseStatus displayName="Sense service Status">
              <value>Stopped</value><alert>High</alert>
            </senseStatus>
          </EDRCompInfo>
          <MDEDevConfig/>
          <AVCompInfo>
            <avSig displayName="Defender AV Security Intelligence Version"><value>1.419.1.0</value></avSig>
          </AVCompInfo>
          <events>
            <event id="130017">
              <severity>Informational</severity><category>Connectivity</category>
              <check>EDRCloud CnC</check><checkresult>Connected</checkresult><guidance></guidance>
            </event>
            <event id="121012">
              <severity>Warning</severity><category>Configuration</category>
              <check>SecurityIntelligenceVersion</check>
              <checkresult>Outdated &lt;b&gt;version&lt;/b&gt;</checkresult>
              <guidance>Update it:&lt;br&gt;&lt;a target='_blank'
                href='https://learn.microsoft.com/x'&gt;Updates&lt;/a&gt; &amp;amp; more</guidance>
            </event>
            <event id="122001">
              <severity>Error</severity><category>Services</category>
              <check>SenseService</check><checkresult>Sense is stopped</checkresult><guidance></guidance>
            </event>
          </events>
        </MDEResults>
        """;

    private const string LinuxXml = """
        <mdatp>
          <general>
            <script_version>1.5.0</script_version>
            <script_run_time>2026-09-27T00:31:39+00:00</script_run_time>
          </general>
          <device_info>
            <device_name display_name="Device Name">db01</device_name>
            <host_name display_name="Host Name">db01.corp.example</host_name>
            <os_family display_name="OS Family">Linux</os_family>
            <av_signature_version display_name="Defender AV Security Intelligence Version">
              1.419.2.0
            </av_signature_version>
          </device_info>
          <events><event id="330002"/><event id="331004"/><event id="332009"/><event id="339999"/></events>
        </mdatp>
        """;

    private const string LinuxCatalogue = """
        <events>
          <event id="331004"><check_name>EDR Cloud Cyber</check_name><tsg>
            Some test connections failed:
            https://learn.microsoft.com/y
          </tsg></event>
        </events>
        """;

    private static readonly string MacXml = LinuxXml.Replace(">Linux<", ">Darwin<", StringComparison.Ordinal).Replace("\"33", "\"23", StringComparison.Ordinal);

    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-analyzer-{Guid.NewGuid():N}");

    public AnalyzerReaderTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [TestMethod]
    public void A_windows_zip_gives_the_device_its_facts_and_its_findings_errors_first()
    {
        AnalyzerReport report = AnalyzerReader.Read(WindowsZip());

        Assert.AreEqual(("windows", "web01", "MDEClientAnalyzerResult.zip"), (report.Platform, report.Host, report.Source));
        Assert.AreEqual(("01Jul2026", "09/27/2026 00:29:59"), (report.AnalyzerVersion, report.RunAt));
        Assert.AreEqual("General Device EDR Antivirus", string.Join(' ', report.Facts.Select(fact => fact.Section).Distinct()));
        AnalyzerFact sense = report.Facts.Single(fact => fact.Name == "Sense service Status");
        Assert.AreEqual(("Stopped", "High"), (sense.Value, sense.Alert));
        Assert.IsTrue(report.Facts.Any(fact => fact.Name == "PowerShell Language mode"), "The name loses its colon.");
        Assert.AreEqual("error warning informational", string.Join(' ', report.Findings.Select(finding => finding.Severity)));
        AnalyzerFinding warning = report.Findings[1];
        Assert.AreEqual(("121012", "Configuration", "SecurityIntelligenceVersion"), (warning.Id, warning.Category, warning.Check));
        Assert.AreEqual("Outdated version", warning.Result);
        Assert.AreEqual("Update it:\nUpdates (https://learn.microsoft.com/x) & more", warning.Guidance);
        Assert.AreEqual((1, 1, 1), (report.Count("error"), report.Count("warning"), report.Count("informational")));
    }

    [TestMethod]
    public void A_linux_zip_is_described_by_its_own_catalogue_where_it_has_one()
    {
        AnalyzerReport report = AnalyzerReader.Read(LinuxZip(catalogue: true, LinuxXml));
        Dictionary<string, AnalyzerFinding> byId = report.Findings.ToDictionary(finding => finding.Id);

        Assert.AreEqual(("linux", "db01.corp.example", "1.5.0"), (report.Platform, report.Host, report.AnalyzerVersion));
        Assert.AreEqual("2026-09-27T00:31:39+00:00", report.RunAt);
        Assert.AreEqual("332009 331004", string.Join(' ', report.Findings.Take(2).Select(finding => finding.Id)));
        Assert.AreEqual(("error", "Antivirus cloud", "the test connections failed"), (byId["332009"].Severity, byId["332009"].Check, byId["332009"].Result));
        Assert.AreEqual("EDR Cloud Cyber", byId["331004"].Check);
        Assert.AreEqual("Some test connections failed:\nhttps://learn.microsoft.com/y", byId["331004"].Guidance);
        Assert.AreEqual(("informational", string.Empty), (byId["330002"].Severity, byId["330002"].Guidance));
        Assert.AreEqual("check 339999", byId["339999"].Check);
        Assert.AreEqual("1.419.2.0", report.Fact("defender av security intelligence version"));
        Assert.AreEqual("Script version", report.Facts[0].Name, "A fact without a name of its own is named from its tag.");
    }

    [TestMethod]
    public void Without_its_catalogue_a_linux_finding_has_this_tools_description()
    {
        AnalyzerReport report = AnalyzerReader.Read(LinuxZip(catalogue: false, LinuxXml));
        AnalyzerFinding warning = report.Findings.Single(finding => finding.Id == "331004");

        Assert.AreEqual("EDR cloud (cyber data)", warning.Check);
        Assert.Contains("linux-support-connectivity", warning.Guidance);
    }

    [TestMethod]
    public void A_mac_is_a_mac() => Assert.AreEqual("macos", AnalyzerReader.Read(LinuxZip(catalogue: true, MacXml)).Platform);

    [TestMethod]
    public void A_real_windows_result_reads_with_its_byte_order_mark_and_its_line_endings()
    {
        AnalyzerReport report = AnalyzerReader.Parse(RealResult("windows-not-onboarded"), "MDEClientAnalyzer.xml");

        Assert.AreEqual(("windows", "lt-con-0101", "15Jul2026"), (report.Platform, report.Host, report.AnalyzerVersion));
        Assert.AreEqual("22/12/2026 10:01:47 PM +00:00", report.RunAt, "As the analyzer wrote it, in the device's own date format.");
        Assert.AreEqual("General Device EDR Configuration Antivirus", string.Join(' ', report.Facts.Select(fact => fact.Section).Distinct()));
        Assert.AreEqual(25, report.Facts.Count);
        AnalyzerFact sense = report.Facts.Single(fact => fact.Section == "EDR" && fact.Value == "Stopped");
        Assert.AreEqual("High", sense.Alert);
        Assert.AreEqual("132029 131001 131020 122047 130011 130012 130010 110005", string.Join(' ', report.Findings.Select(finding => finding.Id)));
        Assert.AreEqual((1, 3, 4), (report.Count("error"), report.Count("warning"), report.Count("informational")));
        Assert.AreEqual(("NetworkProtection", "SmartScreen Service test failed"), (report.Findings[0].Check, report.Findings[0].Result));
    }

    [TestMethod]
    public void A_real_result_from_an_onboarded_windows_device_reads_its_sensor_and_its_ids()
    {
        AnalyzerReport report = AnalyzerReader.Parse(RealResult("windows-onboarded"), "MDEClientAnalyzer.xml");

        Assert.AreEqual(("windows", "lt-con-0101", "22/12/2026 10:54:09 PM +00:00"), (report.Platform, report.Host, report.RunAt));
        Assert.AreEqual(42, report.Facts.Count, "Onboarded, the sensor says more of itself than the 25 facts of one never onboarded.");
        Dictionary<string, AnalyzerFact> edr = report.Facts.Where(fact => fact.Section == "EDR").ToDictionary(fact => fact.Name);
        Assert.AreEqual("11111111-2222-4333-8444-555555555555", edr["Organization Id"].Value);
        Assert.AreEqual("1234567890abcdef1234567890abcdef12345678", edr["Device ID"].Value);
        Assert.AreEqual(("Running", "None"), (edr["Sense service Status"].Value, edr["Sense service Status"].Alert));
        Assert.AreEqual(("10.8742.26100.1", "Medium"), (edr["Sense version"].Value, edr["Sense version"].Alert));
        Assert.AreEqual("132029 131001 121012 131004 122047 130011 130012 110005", string.Join(' ', report.Findings.Select(finding => finding.Id)));
        Assert.AreEqual((1, 4, 3), (report.Count("error"), report.Count("warning"), report.Count("informational")));
    }

    [TestMethod]
    public void A_real_linux_result_with_no_device_details_still_reads()
    {
        AnalyzerReport report = AnalyzerReader.Parse(RealResult("linux-not-onboarded"), "mde.xml");

        Assert.AreEqual(("linux", string.Empty, "1.10.2.161332550"), (report.Platform, report.Host, report.AnalyzerVersion));
        Assert.AreEqual("2026-12-22T22:00:09.407636+00:00", report.RunAt);
        Assert.AreEqual(2, report.Facts.Count, "Only the script's own facts: the device's details are empty.");
        Assert.AreEqual("321035 330002 330005 330008 310002", string.Join(' ', report.Findings.Select(finding => finding.Id)));
        Assert.AreEqual(("warning", "Anti-spoofing"), (report.Findings[0].Severity, report.Findings[0].Check));
    }

    [TestMethod]
    public void An_unpacked_folder_or_the_xml_itself_reads_the_same()
    {
        string windows = Path.Join(folder, "MDEClientAnalyzerResult", "SystemInfoLogs");
        Directory.CreateDirectory(windows);
        File.WriteAllText(Path.Join(windows, "MDEClientAnalyzer.xml"), WindowsXml);
        string linux = Path.Join(folder, "mde_support");
        Directory.CreateDirectory(linux);
        File.WriteAllText(Path.Join(linux, "mde.xml"), LinuxXml);
        File.WriteAllText(Path.Join(linux, "events.xml"), LinuxCatalogue);
        string empty = Path.Join(folder, "empty");
        Directory.CreateDirectory(empty);

        AnalyzerReport unpacked = AnalyzerReader.Read(Path.Join(folder, "MDEClientAnalyzerResult"));

        Assert.AreEqual(("web01", "MDEClientAnalyzerResult"), (unpacked.Host, unpacked.Source));
        Assert.AreEqual("windows", AnalyzerReader.Read(Path.Join(windows, "MDEClientAnalyzer.xml")).Platform);
        Assert.AreEqual("EDR Cloud Cyber", AnalyzerReader.Read(linux + Path.DirectorySeparatorChar).Findings.Single(finding => finding.Id == "331004").Check);
        InputException none = Assert.ThrowsExactly<InputException>(() => AnalyzerReader.Read(empty));
        Assert.AreEqual("analyzer.no.result", none.Code);
    }

    [TestMethod]
    [DataRow("<!DOCTYPE x [<!ENTITY a \"b\">]><MDEResults/>", "analyzer.document.type", DisplayName = "doctype")]
    [DataRow("<MDEResults><events>", "analyzer.not.xml", DisplayName = "broken")]
    [DataRow("<report/>", "analyzer.not.result", DisplayName = "other-xml")]
    public void Xml_that_is_not_an_analyzer_result_is_refused(string data, string code)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => AnalyzerReader.Parse(Encoding.UTF8.GetBytes(data), "result.xml"));

        Assert.AreEqual(code, error.Code);
    }

    [TestMethod]
    public void A_linux_catalogue_that_declares_a_document_type_is_ignored()
    {
        AnalyzerReport report = AnalyzerReader.Parse(Encoding.UTF8.GetBytes(LinuxXml), "mde.xml", "<!DOCTYPE x><events><event id=\"331004\"/></events>"u8.ToArray());

        Assert.AreEqual("EDR cloud (cyber data)", report.Findings.Single(finding => finding.Id == "331004").Check);
    }

    [TestMethod]
    public void A_zip_without_a_result_a_result_past_the_cap_or_a_file_not_there_is_refused()
    {
        string other = Path.Join(folder, "other.zip");
        using (ZipArchive archive = ZipFile.Open(other, ZipArchiveMode.Create))
        {
            Write(archive, "notes.txt", "nothing here");
        }

        string big = Path.Join(folder, "big.zip");
        using (ZipArchive archive = ZipFile.Open(big, ZipArchiveMode.Create))
        {
            Write(archive, "SystemInfoLogs\\MDEClientAnalyzer.xml", new string(' ', AnalyzerReader.MostBytes + 1));
        }

        string bigXml = Path.Join(folder, "big.xml");
        File.WriteAllText(bigXml, new string(' ', AnalyzerReader.MostBytes + 1));
        string broken = Path.Join(folder, "broken.zip");
        File.WriteAllText(broken, "PK not a zip at all");

        Assert.AreEqual("analyzer.no.result", Assert.ThrowsExactly<InputException>(() => AnalyzerReader.Read(other)).Code);
        Assert.AreEqual("analyzer.too.large", Assert.ThrowsExactly<InputException>(() => AnalyzerReader.Read(big)).Code);
        Assert.AreEqual("analyzer.too.large", Assert.ThrowsExactly<InputException>(() => AnalyzerReader.Read(bigXml)).Code);
        Assert.AreEqual("analyzer.unreadable", Assert.ThrowsExactly<InputException>(() => AnalyzerReader.Read(broken)).Code);
        Assert.AreEqual("analyzer.unreadable", Assert.ThrowsExactly<InputException>(() => AnalyzerReader.Read(Path.Join(folder, "gone.zip"))).Code);
    }

    [TestMethod]
    public void Html_snippets_become_text_with_their_links()
    {
        string text = "See <a target='_blank' href=\"https://a.example/x\">the <b>docs</b></a><br/>then &lt;retry&gt;";

        Assert.AreEqual("See the docs (https://a.example/x)\nthen <retry>", AnalyzerReader.Plain(text));
        Assert.AreEqual("a\nb", AnalyzerReader.Plain("  a  \n\n  b  "));
    }

    [TestMethod]
    public void A_finding_id_is_described_by_its_platform_and_severity_digits()
    {
        Assert.AreEqual(("linux", "warning", "Connectivity", "EDR cloud (cyber data)", "some test connections failed"), AnalyzerCatalogue.Describe("331004"));
        Assert.AreEqual(("macos", "error", "Processes", "Defender processes", "not running"), AnalyzerCatalogue.Describe("212002"));
        Assert.AreEqual(("windows", "informational", "Other", "check 1", string.Empty), AnalyzerCatalogue.Describe("1"));
        Assert.AreEqual((string.Empty, "informational", "Other", "check ", string.Empty), AnalyzerCatalogue.Describe(string.Empty));
        Assert.AreEqual(string.Empty, AnalyzerCatalogue.GuidanceFor("macos", "Connectivity"));
        Assert.AreEqual(3, new AnalyzerFinding("x", "odd", "c", "k", "r").Rank);
    }

    private static void Write(ZipArchive archive, string name, string text)
    {
        using StreamWriter writer = new(archive.CreateEntry(name).Open());
        writer.Write(text);
    }

    // A Windows result, as its analyzer zips it: the report, the XML with a backslash in its name, and more beside.
    private string WindowsZip()
    {
        string path = Path.Join(folder, "MDEClientAnalyzerResult.zip");
        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);
        Write(archive, "MDEClientAnalyzer.htm", "<html></html>");
        Write(archive, "SystemInfoLogs\\MDEClientAnalyzer.xml", WindowsXml);
        Write(archive, "EventLogs\\System.evtx", new string('\0', 64));
        return path;
    }

    private string LinuxZip(bool catalogue, string xml)
    {
        string path = Path.Join(folder, catalogue ? "mde_support.zip" : "mde_support_binary.zip");
        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);
        Write(archive, "mde.xml", xml);
        Write(archive, "log.txt", "collected");
        if (catalogue)
        {
            Write(archive, "events.xml", LinuxCatalogue);
        }

        return path;
    }

    // One of the real results in Analyzer/Results, embedded byte for byte.
    private static byte[] RealResult(string name)
    {
        using Stream stream = typeof(AnalyzerReaderTests).Assembly.GetManifestResourceStream($"analyzer-{name}.xml")!;
        using MemoryStream copy = new();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
