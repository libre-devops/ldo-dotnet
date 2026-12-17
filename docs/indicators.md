# Indicators

The Indicators page lists the tenant's custom indicators of compromise in Defender for Endpoint,
as `ldo xdr indicators` does: the file hashes, IP addresses, domains, URLs and certificates
Defender is told to block, allow, warn on or audit. It reads Defender for Endpoint's own API
(`https://api.securitycenter.microsoft.com/api/indicators`), and only reads: nothing on the page
makes, changes or removes an indicator.

## What it needs

Defender for Endpoint has no read-only permission for indicators: listing them needs the same
permission as making them.

- An app needs `Ti.ReadWrite.All` on the WindowsDefenderATP API to see every indicator. With
  `Ti.ReadWrite` it sees only the indicators it made itself.
- A person (the Azure CLI's sign-in included) needs `Ti.ReadWrite`.

Whatever the permission allows, the page only reads. Defender for Endpoint has an API in the
public and US Government clouds; a profile in the China cloud is told so before anything is sent.

## Reading them

**Load indicators** reads every indicator the sign-in can see, following Defender's pages, and
shows them the newest first. What is read is then shown without reading again:

- **All** types, or only **File hashes** (SHA-1, SHA-256 and MD5 hashes), **IP addresses**, **Domains**,
  **URLs** or **Certificates**.
- The filter keeps the indicators holding every word typed, in their value, title, description,
  type, action or who made them.

Each indicator shows what Defender does on seeing it (red for a block, green for an allow, amber
for a warning, an audit or a legacy alert), its value, title, severity, who made it, its type and
when it expires. An indicator that expired is marked in red, and one that expires within a week in
amber; the rail marks the page while any expires within a week, so it can be renewed in time.

Choose an indicator to see the rest of it: its type and action, severity, whether it raises an
alert, the device groups it applies to (all devices when it names none), the application it is for,
its description and recommended actions, when and by whom it was made and last changed, when it
expires, and its ID. **Copy value** puts the hash, address, domain, URL or thumbprint on the
clipboard, for a hunt or a ticket. Choosing it again closes it.
