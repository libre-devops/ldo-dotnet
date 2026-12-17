# Pivot

The Pivot page finds where IP addresses, files' hashes or users have been seen, as
`ldo xdr pivot` does. Answering that by hand means knowing which of Defender XDR's tables has a
column for the value, and what each table calls it (`RemoteIP`, `IPAddress`, `SenderIPv4`). The
page writes one Advanced Hunting query over every table with such a column instead, and asks it
through Graph's hunting API (`POST /v1.0/security/runHuntingQuery`). It only reads.

## What it needs

The same as the [Hunting](hunting.md) page: `ThreatHunting.Read.All` on Graph. Each search is one
hunt, and counts against the tenant's hunting quota.

## Searching

Paste the indicators, one a line or separated by commas or spaces, up to 1,000 at once, and
choose what they are:

- **IP addresses**: one address each, IPv4 or IPv6 (a range is not searched). An IPv4 address is
  also looked for as IPv6 writes it (`::ffff:203.0.113.7`), which device events hold.
- **File hashes**: MD5, SHA-1 or SHA-256, told apart by their length.
- **Users**: user principal names, such as `alice@contoso.example`.

Each is checked before anything is sent, and one that is not of the kind is named. Choose how far
back: the last 24 hours, 7 days (the default, as the CLI's) or 30 days, which is as far as
Advanced Hunting keeps.

The tables and columns come from Microsoft's advanced hunting reference: a column is searched when
its name says it holds the kind (an address in `RemoteIP`, `IPAddress`, `SenderIPv4` and the
rest, a hash in `SHA256` and `InitiatingProcessSHA256`, a user in `AccountUpn`). Hashes and users
match whatever their case.

## What it shows

Each place an indicator was seen: the table and column, how many events, and how long ago the last
was, each indicator's newest first. Above them, how many of the indicators were seen, and how many
columns in how many tables were searched.

Tenants differ: a table comes with a product the tenant may not have, and Microsoft adds and
renames columns. The query is written so that a missing table or column does not fail it, and each
table also says which columns it really has. So the page says which indicators were seen nowhere,
and separately which tables and columns this tenant does not have and so were not searched: "not
seen" is never said of somewhere that was not searched.

Choose a sighting to see when its first and last events were, with a hunt that shows those events:
the table, the window, and the indicator in that column. **Copy query** puts it on the clipboard,
and **Open in Hunting** opens it on the [Hunting](hunting.md) page to run there.
