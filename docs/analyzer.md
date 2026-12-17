# Client analyzer

The Client analyzer page shows what MDE Client Analyzer found, device by device, as
`ldo xdr analyzer` does. The analyzer is Microsoft's tool for troubleshooting a device's
Defender for Endpoint sensor: run on the device, it checks the services, the connections to
Defender's cloud and the configuration, and writes what it found into a zip.

## Opening results

**Open results...** asks for the files, several at once, or drop them on the page. Each can be:

- the zip the analyzer writes: `MDEClientAnalyzerResult.zip` on Windows, the support tool's zip
  on Linux and macOS;
- the folder that zip unpacks to;
- the results XML itself: `SystemInfoLogs\MDEClientAnalyzer.xml` on Windows, `mde.xml` on Linux
  and macOS.

They are read on this computer: nothing is sent, and the page needs no sign-in. Only the results
XML is read from a zip, in memory, so nothing in it is unpacked to the disk. A results file larger
than 16 MB is refused, and so is XML that declares a document type (the analyzers never write one,
and it is where entity expansion attacks start). A file that cannot be read is named above the
results, and the rest still open. Opening a file again replaces what it said before.

## What it shows

Each device on the left: its name, its platform and the file, when the analyzer ran, and how many
errors, warnings and informational findings it has. Choose one to see its findings alone; choose it
again to see every device's. The rail marks the page when a device has an error or a warning.

**Findings** lists what each check found, errors first, then warnings, then the rest, each device's
in the order its analyzer wrote them. Narrow them to warnings and errors, or errors alone, or by
words typed. Choose one for the rest of it: its category, its id, what it found, and what to do
about it, with the analyzer's links written out. **Copy finding** puts it all on the clipboard, to
paste into a ticket.

**Properties** lists what the analyzer recorded about each device: the OS, the versions, the services'
states, with the analyzer's own judgement of a fact where it gave one (a High is shown in red).

The Linux and macOS analyzer records each finding as an id alone, and its catalogue of what each id
means ships beside the tool, not always in its results. When the results carry that catalogue
(`events.xml`), its names and guidance are used. When they do not, the page describes the checks it
knows itself, as ldo-cli does, and shows any other by its id.
