# Alerts

The Alerts page lists the alerts Defender for Endpoint raised lately, the newest first, as
`ldo xdr alerts` does. It reads Defender for Endpoint's own API
(`https://api.securitycenter.microsoft.com/api/alerts`), and only reads: nothing on the page
changes an alert. The incidents those alerts are in, with Defender XDR's other alerts, are on the
[Incidents](incidents.md) page; one device's alerts are in its details on the
[Devices](devices.md) page.

## What it needs

An app needs `Alert.Read.All` (or `Alert.ReadWrite.All`) on the WindowsDefenderATP API. A person
(the Azure CLI's sign-in included) needs a Defender role that can view data, such as Security
Reader, and sees only the alerts on devices in the device groups that role covers. Defender for
Endpoint has an API in the public and US Government clouds; a profile in the China cloud is told
so before anything is sent.

## Reading them

**Load alerts** reads those raised in the last 24 hours, 7 days (the default, as the CLI's) or 30
days; choosing another reads again. Defender filters by when each was raised, and up to 1,000 are
read at once, the newest; when there may be more, the page says to choose a shorter window.

What is read is then shown without reading again:

- Open alerts only, unless **Include resolved** is chosen.
- **All** severity, **Medium and above**, or **High** only.
- The filter keeps the alerts holding every word typed, in their title, device, category,
  incident, techniques or source.

Each alert shows its severity, title, device, category, what raised it (EDR, Antivirus,
SmartScreen, a custom indicator or detection, an automated investigation, or Defender's own name
for anything else), its incident, status and how long ago it was raised. The rail marks the page
while any high-severity alert is open.

Choose an alert to see the rest of it: its status, device, incident, category, source, MITRE
ATT&CK techniques, classification and determination, who it is assigned to, when it was raised and
last active, and its ID, which **Copy alert ID** puts on the clipboard. Choosing it again closes
it.
