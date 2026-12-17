# Timeline

The Timeline page shows what one device did lately, the newest first, as `ldo xdr timeline`
does. Defender has no API for the portal's device timeline: the portal reads an internal service
that no app registration or Azure CLI sign-in can call. The events behind it are in Advanced
Hunting's device tables, though, so the page asks Advanced Hunting for them, through Graph's
hunting API (`POST /v1.0/security/runHuntingQuery`). It only reads: nothing on the page changes a
device.

Open it from the rail and type a device's name, or choose a device on the [Devices](devices.md)
page and press **Open timeline**, which opens this page on that device and reads it.

## What it needs

The same as the [Hunting](hunting.md) page: `ThreatHunting.Read.All` on Graph. Each read is one
hunt, and counts against the tenant's hunting quota.

## Reading one

Type the device's FQDN or its host name. A host name on its own also finds the device by the first
part of its name (`web01` finds `web01.corp.example`), never a longer name (`web010`). Anything
that is not a device name is refused before a query is sent, so nothing typed can change the query.

Choose how far back: the last hour, 24 hours (the default, as the CLI's), 7 days or 30 days.
Advanced Hunting keeps 30 days of device events; the portal's own timeline reaches further back.

Choose the kinds of event, all of them at first:

| Chip | Table | What each event shows |
| --- | --- | --- |
| Processes | `DeviceProcessEvents` | The command line |
| Network | `DeviceNetworkEvents` | The remote address, port and URL, or what is listening |
| Files | `DeviceFileEvents` | The file's path |
| Registry | `DeviceRegistryEvents` | The key, and the value set |
| Logons | `DeviceLogonEvents` | The kind of logon, and where from |
| Image loads | `DeviceImageLoadEvents` | The library's path |
| Other | `DeviceEvents` | The command line, path, URL or address |
| Alerts | `AlertEvidence` and `AlertInfo` | The alert's title, with its severity as the action |

The kinds chosen go into the query, and the newest 1,000 events are read. A busy server writes
thousands of events an hour, so leaving out the noisy kinds (image loads, network) lets the read
reach further back; when the 1,000 are reached, the page says so.

## What it shows

Each event shows its time (in local time), kind, detail, its action (Defender's `ActionType`, or an
alert's severity), and the account and process behind it. After a read, each kind's chip says how
many of it were found, and turning a chip off or on narrows what is shown without reading again; a
kind turned on that the read did not ask for says to read again. The filter keeps the events
holding every word typed, in their detail, action, account, process, kind or ID.

When the events come from more than one device of the name, the page says which, by name and
device ID: a rebuilt device keeps its name and gets a new ID.

Choose an event to see the rest of it: its time, kind, action and detail (an alert's severity and
title), account, process, device, device ID, and its report ID (an alert's ID). **Copy details**
puts the detail on the clipboard, for a hunt or a ticket. Choosing it again closes it.

What the portal adds on top of the events, such as flags set on its timeline and its grouping of
related events, is not in the tables, so is not here.
