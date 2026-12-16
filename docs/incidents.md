# Incidents

The Incidents page is Defender XDR's incident queue, Sentinel's incidents included: the same
queue as `ldo xdr incidents`. It reads it from Microsoft Graph
(`GET /v1.0/security/incidents?$expand=alerts`), which needs `SecurityIncident.Read.All` on the
sign-in and a Defender XDR role such as Security Reader. The Azure CLI's sign-in never carries
that permission, so use a profile that signs in in a browser with an app that has it. The page
only reads: nothing in the tenant changes.

## What it shows

The incidents raised over the window chosen (the last 30 days, 7 days or 24 hours; 7 days to
start with), open ones only unless **Open only** is turned off. Open means active, in progress
or awaiting action. They come most severe first, and newest first within a severity, each with
its ID, the services that raised its alerts, its status, its owner and how long ago it was
raised.

Graph is asked for the window, and for the statuses when **Open only** is on, so only those come
back. Choosing a window or turning **Open only** on or off reads the queue again; the rest of the
page works on what was read:

- the severity chips (High, Medium, Low, Informational) show and hide each severity, and say how
  many of each were read;
- the filter (Ctrl+F) keeps the incidents whose title, ID, owner, services, devices, users or
  tags hold what is typed;
- under them, how many incidents each service raised an alert in.

The page reads the queue when the app starts on a profile and when **Refresh** is pressed. The
rail marks it while an open high-severity incident waits.

## One incident

Choose an incident to see:

- what it is: its ID, severity, status, owner, when it was raised and last changed, its
  classification and determination, the services that raised its alerts, the devices and users
  they name, its tags, and why it was resolved if it was;
- its alerts, oldest first: each one's title, the service that raised it, its severity and when,
  and the devices and users its evidence names;
- its comments;
- **Copy portal link**, which copies its page in the Defender portal.

A second click on the incident closes it.

## In a runbook

An `incidents` step reads the queue as part of a runbook: for example the day's open
high-severity incidents, expecting none.

```json
{ "id": "queue", "kind": "incidents", "after": ["pim"], "severity": "high", "expect": "none" }
```

It looks back over the last 24 hours unless `window` says otherwise, reads open incidents unless
`status` is `any`, and reads every severity unless `severity` names the least severe. With
`"expect": "none"` any incident it finds needs a look, so the run says so, and a `jira` step after
it records the incidents with the rest of the day's checks. See [Runbooks](runbooks.md).

## If it cannot be read

A refusal says why, and what to do. A 401 or 403 is most often the missing permission above;
Graph's own codes for a tenant that is disabled or not licensed keep their own hint.
