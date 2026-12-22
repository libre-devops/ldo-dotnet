# Real analyzer results

The results XML from two real MDE Client Analyzer runs, kept byte for byte so the reader is tested
on what the analyzers write, not only on what its tests make up: Windows' UTF-8 byte order mark
and CRLF line endings, its two date formats, and Linux's empty `device_info`.

- `windows-not-onboarded.xml`: `SystemInfoLogs\MDEClientAnalyzer.xml` from MDEClientAnalyzer
  `15Jul2026` (`MDEClientAnalyzer.cmd -r`), on a Windows 11 Pro lab VM never onboarded, with
  its Sense service stopped.
- `windows-onboarded.xml`: the same from the same VM ten minutes after it was onboarded, with
  its sensor running: it adds the device's and the organisation's ids, the sensor's versions
  and its proxy.
- `linux-not-onboarded.xml`: `mde.xml` from the Linux support tool `1.10.2` (`MDESupportTool -d`),
  on an AlmaLinux 9 lab VM with the agent installed but not onboarded. The tool could not read
  the device's details there, so `device_info` is empty.

Only the device's name was changed, to a made-up one, and in the onboarded one the device's id
and the organisation's id, to made-up ones of the same length. None holds an address or an
account: check a new one for those and for ids before it goes in, and never add the zip itself.
