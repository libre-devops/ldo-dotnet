# Incidents

The Incidents page is Defender XDR's incident queue, Sentinel's incidents included: the same
queue as `ldo xdr incidents`. It reads it from Microsoft Graph
(`GET /v1.0/security/incidents?$expand=alerts`), which needs `SecurityIncident.Read.All` on the
sign-in and a Defender XDR role such as Security Reader. The Azure CLI's sign-in never carries
that permission, so use a profile that signs in in a browser with an app that has it. Reading
changes nothing; changing incidents is a form of its own, reviewed before anything is sent (see
[Changing incidents](#changing-incidents)).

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
- **Manage incident...**, which opens the change form for it;
- **Copy portal link**, which copies its page in the Defender portal.

A second click on the incident closes it.

## Changing incidents

**Manage incident...** on an incident, or tick several and press **Manage n incidents...**, opens a form like
`ldo xdr incidents assign`, `status`, `classify`, `close`, `comment` and `tag` in one. Each field
is left as it is unless a chip says otherwise:

- **Owner**: me (whoever is signed in, read from Graph when the plan is made), nobody, or someone
  else by their sign-in name;
- **Status**: active, in progress or resolved, and when resolved, why;
- **Classification**: true positive, informational expected activity or false positive, each with
  the determinations that go with it;
- **Tags** to add and to take away, with commas between;
- a **Comment**, added to each incident.

**Review** reads each incident first and plans only what differs from what was asked: an owner,
status or classification it has already is left alone, tags it has are not added again, and a
comment it already holds is not added a second time. An incident merged into another is left
alone, and says which one to change instead. So reviewing the same change twice sends nothing
the second time.

The plan says what will change on each incident, and any can be left out. A field change is one
`PATCH /v1.0/security/incidents/{id}` holding only the fields that change, and a comment is a
`POST` of its own after it, so a comment counts as a change of its own: at most 20 are sent in one
go. Each is sent once, and never again if no answer comes back; a refusal stops the rest, and the
queue is read again afterwards. An incident changed is unticked; one refused stays ticked, to try
again.

![Changing two incidents: the plan, with what will change on each](images/triage-plan.png)

Changing an incident needs `SecurityIncident.ReadWrite.All` on the sign-in, and a role that may
manage incidents, such as Security Operator. A refusal for want of either says so. While the form
is open the profile cannot be switched.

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
