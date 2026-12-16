# Devices

The Devices page looks devices up in Defender for Endpoint, as `ldo xdr machines` does, lists
those not seen lately, and shows what Defender has found on the one chosen, as `ldo xdr alerts
--device` and `ldo xdr vulns` do. It reads Defender for Endpoint's own API
(`https://api.securitycenter.microsoft.com/api/machines`), not Graph, and only reads: nothing on
the page changes a device.

## What it needs

A person (the Azure CLI's sign-in included) needs a Defender role that can see devices, such as
Security Reader, and sees only the device groups that role covers. An app needs
`Machine.Read.All` on the WindowsDefenderATP API. A device's alerts need `Alert.Read.All` (or
`Alert.ReadWrite.All`) for an app, and a role that can view data for a person; its vulnerabilities
need `Vulnerability.Read.All` for an app, or `Vulnerability.Read` and a role that can view
vulnerability management data for a person. Each is read on its own, so one refused leaves the
other shown, with what it needs. Defender for Endpoint has an API in the public
and US Government clouds; a profile in the China cloud is told so before anything is sent.

Defender allows 100 calls a minute and 1,500 an hour. Looking up a name takes one to three calls
(see below), so a long list is best looked up in parts.

## Looking devices up

Type or paste host names or FQDNs, one or many: they can be split by lines, commas, semicolons,
tabs or spaces, and a name given twice is looked up once. Up to 200 at a time. Every name is
checked before any is read, and a name holding anything but letters, digits, dots, hyphens and
underscores is refused, so nothing typed reaches Defender's query as anything but a name.

Each name is looked up as Defender finds it:

1. the name as given, as `computerDnsName`;
2. for an FQDN not found, its first label (`web01.corp.example` is tried as `web01`);
3. for a short name not found, the devices whose name starts with it and a dot, keeping only
   those whose first label is the name exactly, so `web01` never finds `web010`.

A name found under another spelling says what it was asked as. A name with more than one record
(a device rebuilt or joined again keeps its old one) shows the newest first and says how many;
the details list the older records, which are likely stale. A name not in Defender stays in the
list, in red, and the rail is marked while any is missing.

## Not seen lately

**Not seen for** lists the devices whose last full report is older than 7, 30 or 90 days, the one
silent longest first. Defender does the filtering (`lastSeen lt ...`), so only those come back. The
rail is marked while any are listed. **List devices not seen lately** in the command palette
(Ctrl+K) reads them too.

## A device's details

Choose a device to see what Defender has found on it, then its record. Its findings are read when
it is first chosen (two calls), and again only once the list is read again:

- **Open alerts**, the newest first, each with its severity, when it was raised, its status and
  the incident it is in. Resolved ones are counted, not listed.
- **Vulnerabilities**, the most severe first and the highest scored within a severity, counted by
  severity, each with its CVE, CVSS score, Defender's description and whether an exploit is
  verified or public. The first 25 are listed and the rest counted. A device with more than
  Defender sends at once is told to use its export of software vulnerabilities per device.

Its record is its Defender ID, health, when it was last and first seen, its
operating system with its build, its risk, exposure and value, its device group and tags, its
last address and the address it was last seen from, and its Entra device ID. **Copy Defender ID**
puts the ID on the clipboard, for the CLI or the portal. Choosing it again closes the details.

Health reads green for a sensor reporting (Active), amber for one in trouble (Impaired
communication, No sensor data and the like) and grey for one gone quiet (Inactive).
