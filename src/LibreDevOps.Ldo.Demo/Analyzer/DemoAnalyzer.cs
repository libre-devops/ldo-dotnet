using System.Text;
using LibreDevOps.Ldo.MicrosoftCloud.Analyzer;

namespace LibreDevOps.Ldo.Demo.Analyzer;

/// <summary>
/// MDE Client Analyzer results for the made-up tenant, laid out as the analyzers write them:
/// lt-con-0087, whose Sense service has stopped (the stale device the Devices page shows), a
/// kiosk whose security intelligence is behind, and a Linux web server that cannot reach the
/// antivirus cloud. Every name, version and check here is made up.
/// </summary>
public static class DemoAnalyzer
{
    /// <summary>The laptop's result, as Windows' analyzer writes it, its guidance HTML escaped inside the XML.</summary>
    public const string Laptop = """
        <?xml version="1.0" encoding="utf-8"?>
        <MDEResults>
          <general>
            <psLanguageMode displayName="PowerShell Language mode: "><value>FullLanguage</value></psLanguageMode>
            <scriptVersion displayName="Script Version: "><value>02Nov2026</value></scriptVersion>
            <scriptRunTime displayName="Script RunTime: "><value>12/15/2026 16:42:10</value></scriptRunTime>
          </general>
          <devInfo>
            <deviceName displayName="Device Host Name"><value>lt-con-0087</value></deviceName>
            <osName displayName="Device Operating System"><value>Windows 11 Enterprise</value></osName>
            <osBuild displayName="OS Build"><value>10.0.22631.4602</value></osBuild>
          </devInfo>
          <EDRCompInfo>
            <senseStatus displayName="Sense service Status"><value>Stopped</value><alert>High</alert></senseStatus>
            <senseVersion displayName="Sense version"><value>10.8760.22631.4602</value></senseVersion>
            <orgId displayName="Onboarded to organisation"><value>Contoso (demo)</value></orgId>
          </EDRCompInfo>
          <MDEDevConfig>
            <tamper displayName="Tamper protection"><value>On</value></tamper>
          </MDEDevConfig>
          <AVCompInfo>
            <avMode displayName="Defender AV mode"><value>Active</value></avMode>
            <avSig displayName="Defender AV Security Intelligence Version"><value>1.421.118.0</value><alert>Medium</alert></avSig>
            <avEngine displayName="Defender AV engine version"><value>1.1.24090.11</value></avEngine>
          </AVCompInfo>
          <events>
            <event id="130017">
              <severity>Informational</severity><category>Connectivity</category>
              <check>EDR cloud (command and control)</check><checkresult>Connected through the proxy</checkresult><guidance></guidance>
            </event>
            <event id="121012">
              <severity>Warning</severity><category>Antivirus</category>
              <check>Security intelligence version</check>
              <checkresult>Older than 7 days: 1.421.118.0</checkresult>
              <guidance>Update it:&lt;br&gt;&lt;a target='_blank' href='https://learn.microsoft.com/defender-endpoint/manage-updates-baselines-microsoft-defender-antivirus'&gt;Manage Defender updates&lt;/a&gt;</guidance>
            </event>
            <event id="122001">
              <severity>Error</severity><category>Services</category>
              <check>Sense service</check><checkresult>The Sense service is stopped: &lt;b&gt;the device sends no EDR data&lt;/b&gt;</checkresult>
              <guidance>Start it, then read the &lt;a href='https://learn.microsoft.com/defender-endpoint/troubleshoot-onboarding'&gt;onboarding troubleshooting&lt;/a&gt; page if it stops again.</guidance>
            </event>
          </events>
        </MDEResults>
        """;

    /// <summary>The kiosk's result.</summary>
    public const string Kiosk = """
        <?xml version="1.0" encoding="utf-8"?>
        <MDEResults>
          <general>
            <scriptVersion displayName="Script Version: "><value>02Nov2026</value></scriptVersion>
            <scriptRunTime displayName="Script RunTime: "><value>12/16/2026 08:05:31</value></scriptRunTime>
          </general>
          <devInfo>
            <deviceName displayName="Device Host Name"><value>ws-con-0019</value></deviceName>
            <osName displayName="Device Operating System"><value>Windows 10 Enterprise LTSC</value></osName>
          </devInfo>
          <EDRCompInfo>
            <senseStatus displayName="Sense service Status"><value>Running</value></senseStatus>
          </EDRCompInfo>
          <AVCompInfo>
            <avSig displayName="Defender AV Security Intelligence Version"><value>1.421.102.0</value><alert>Medium</alert></avSig>
          </AVCompInfo>
          <events>
            <event id="130017">
              <severity>Informational</severity><category>Connectivity</category>
              <check>EDR cloud (command and control)</check><checkresult>Connected</checkresult><guidance></guidance>
            </event>
            <event id="121012">
              <severity>Warning</severity><category>Antivirus</category>
              <check>Security intelligence version</check>
              <checkresult>Older than 7 days: 1.421.102.0</checkresult>
              <guidance>Update it:&lt;br&gt;&lt;a target='_blank' href='https://learn.microsoft.com/defender-endpoint/manage-updates-baselines-microsoft-defender-antivirus'&gt;Manage Defender updates&lt;/a&gt;</guidance>
            </event>
            <event id="131020">
              <severity>Informational</severity><category>Configuration</category>
              <check>Cloud-delivered protection</check><checkresult>On</checkresult><guidance></guidance>
            </event>
          </events>
        </MDEResults>
        """;

    /// <summary>The Linux server's result, as its analyzer writes it, without its catalogue.</summary>
    public const string Server = """
        <mdatp>
          <general>
            <script_version>1.6.2</script_version>
            <script_run_time>2026-12-16T07:58:12+00:00</script_run_time>
          </general>
          <device_info>
            <device_name display_name="Device Name">web01</device_name>
            <host_name display_name="Host Name">web01.contoso.example</host_name>
            <os_family display_name="OS Family">Linux</os_family>
            <os_version display_name="OS Version">Ubuntu 22.04.5 LTS</os_version>
            <app_version display_name="Defender version">101.24092.0004</app_version>
          </device_info>
          <events><event id="330002"/><event id="330005"/><event id="332009"/><event id="310002"/><event id="321035"/></events>
        </mdatp>
        """;

    /// <summary>The results, each read as the page reads a file, with the name of the zip it came in.</summary>
    /// <returns>The results.</returns>
    public static IReadOnlyList<(AnalyzerReport Report, string Path)> Reports() =>
    [
        (AnalyzerReader.Parse(Encoding.UTF8.GetBytes(Laptop), "lt-con-0087-MDEClientAnalyzerResult.zip"), "demo/lt-con-0087-MDEClientAnalyzerResult.zip"),
        (AnalyzerReader.Parse(Encoding.UTF8.GetBytes(Kiosk), "ws-con-0019-MDEClientAnalyzerResult.zip"), "demo/ws-con-0019-MDEClientAnalyzerResult.zip"),
        (AnalyzerReader.Parse(Encoding.UTF8.GetBytes(Server), "web01-mde_support.zip"), "demo/web01-mde_support.zip"),
    ];
}
