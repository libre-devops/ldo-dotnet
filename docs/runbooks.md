# Runbooks

A runbook is a day's checks written down once: sign in, activate a role, run the hunts, and
record what they found in Jira. Runbooks are flows made of what the app's pages do, so they
come after those pages on the rail, under **Runbooks**: each runbook in the settings file has a
page of its own, in **Team runbooks** above My runbooks, which draws its steps as a diagram and
runs them on a click. A step that fails keeps the rest: fix what failed, then select **Re-run
failed steps**, on the panel of a step that failed or was cancelled. It runs every step that failed
or was cancelled, and the steps skipped behind them, and keeps the ones that succeeded. It is
there for the same day and the same inputs: once the day has turned, or an input has been changed
since the run, it isn't offered, and **Run** starts again from the first step. Each run, a re-run
included, asks again for a sign-in that an earlier run was refused, so a sign-in made since, such
as `az login` in a terminal, is picked up.

Runbooks go in the settings file (`%APPDATA%\ldo-dotnet\settings.json`, under `LDO_DOTNET_HOME`,
or [the Store app's own folder](profiles.md#where-the-files-are)), beside the profiles, under
`runbooks`. A runbook's key is its id, in
lower-case letters, digits and hyphens:

```json
{
  "runbooks": {
    "windows-11-daily-checks": {
      "name": "Windows 11 daily checks",
      "purpose": "Checks the Windows 11 estate and records what it found.",
      "steps": [
        { "id": "sign-in", "kind": "sign-in" },
        { "id": "pim", "kind": "pim", "after": ["sign-in"], "area": "entra",
          "role": "Security Reader", "reason": "Daily checks", "duration": "1h" },
        { "id": "devices", "kind": "hunt", "after": ["pim"], "name": "Devices not seen today",
          "window": "7d", "query": ["DeviceInfo", "| summarize Last = max(Timestamp) by DeviceName",
                    "| where Last < ago(1d)"] },
        { "id": "jira", "kind": "jira", "after": ["devices"], "issue": "OPS-123" }
      ]
    }
  }
}
```

A runbook has a `name`, an optional `purpose`, optional `inputs` (what it asks for at Run, see
[Asking for something at Run](#asking-for-something-at-run)), and its `steps` in order. Every step has an `id`
and a `kind`, and may have a `name` and a `purpose` (each kind has its own words otherwise), and
`after`: the steps it waits for, which must come before it. Steps that wait for the same ones
run side by side. Any step but a sign-in may also have `only_if`, to run only when steps before it
ended a certain way (see [Only if](#only-if)).

| kind      | keys                                                         | what it does |
|-----------|--------------------------------------------------------------|--------------|
| `sign-in` | optional `profile`: the name of one of the settings file's Microsoft profiles (it waits for nothing) | checks the Microsoft profile's sign-in before anything else starts; with a `profile`, it fails on any other profile before anything is asked of the tenant, so the steps that wait for it do not run |
| `pim`     | `area` (`entra`, `groups` or `azure`), `role`, `reason`, and optionally `scope`, `duration`, `ticket` and `ticket_system` | activates the role, unless it is active already or its activation is in progress; passes, needing a look, if you hold no such role at all |
| `hunt`    | `query`: KQL, as one string or a list of lines; optional `window`: `30d` (the default), `7d`, `24h` or `1h`; optional `expect`: `none` or `some`; optional `workspace`: a Log Analytics or Sentinel workspace's Workspace ID, resource id or name | runs the query through Microsoft Graph's advanced hunting, or in the workspace when it names one (see [Hunting](hunting.md#in-a-log-analytics-workspace)), looking that far back; a step that finds what it did not expect needs a look |
| `incidents` | optional `window`: `24h` (the default), `7d`, `30d`, `1h`, or `any` for open incidents however old (only with `status` `open`); optional `by`: `created` (the default) or `updated`, the time the window is on (left out with `any`); optional `severity`: the least severe to read, `high`, `medium`, `low` or `informational` (every severity when not given); optional `status`: `open` (the default) or `any`; optional `owner`: `anyone` (the default), `unassigned` or `me`, the account the profile signs in with; optional `sources`: a list of the services the incidents' alerts come from, each once, of `endpoint`, `identity`, `cloud-apps`, `office`, `xdr`, `entra`, `app-governance`, `dlp`, `cloud`, `sentinel` and `insider-risk` (any service when not given); optional `expect`: `none` or `some` | reads Defender XDR's incident queue, Sentinel's included, changing nothing; a step that finds what it did not expect needs a look. Its table: Id, Severity, Status, Title, Owner, Sources, Devices, Users, Created, Updated |
| `alerts` | the same keys as `incidents` but `by`, `owner` and `sources`, and with no `any` window: optional `window`, `severity`, `status` (`open`, the default, is those not resolved: new or in progress) and `expect`; optional `source`: `endpoint` (the default) or `all` | reads Defender for Endpoint's alerts, or with `source` `all` every Defender XDR service's (Office 365, Identity, Cloud Apps, Entra ID Protection and the rest) through Microsoft Graph's `alerts_v2`, with a Source column naming each alert's service before its title, changing nothing: the newest 1,000 of those it asks for in the window (its severity and status are applied first, so an older alert it wants is never left out for newer ones it does not), and its summary says when there may be more, which needs a look and never counts as finding none; a step that finds what it did not expect needs a look |
| `devices` | optional `older_than`: a number of days from `1d` to `365d` (`30d` when not given), as `ldo xdr stale` takes it; optional `expect`: `none` or `some` | lists the devices Defender for Endpoint has not seen for that long, the one silent longest first, changing nothing; a step that finds what it did not expect needs a look. It needs a Defender role that can see the devices (see [Devices](devices.md)) |
| `expiry` | optional `within`: a number of days from `1d` to `365d` (`30d` when not given), as `ldo keyvault expiry --within` takes it; optional `service_principals`: `true` to read the enterprise apps too | finds the app registrations' secrets and certificates, and what the profile's `vaults` hold, that have ended or end within the days, soonest first, changing nothing, as the Expiry page reads them; anything it finds needs a look, and so does a vault it could not read, said beside the rest and counted in the summary, and then it never counts as finding none |
| `approvals` | nothing more | lists the PIM requests waiting on you to approve them, in Azure, Entra and groups, newest first, with who asked, their reason and ticket, changing nothing: you decide them on the Approvals page; anything waiting needs a look, and so does an area it could not read, said beside the rest and named in the summary, and then it never counts as finding none |
| `ingestion` | optional `workspace`: a Log Analytics or Sentinel workspace's Workspace ID, resource id or name (the profile's `workspace` when not given); optional `window`: a number of days from `1d` to `730d` (`30d` when not given); optional `quiet_after`: hours or days shorter than the window, such as `24h` (the default) or `2d`, as `ldo logs ingestion` takes them | reads the workspace's Usage table to see which tables are receiving data, changing nothing; a table that has received nothing for longer than `quiet_after` needs a look, and comes first, as does a workspace where no table received anything (see [Stale tables](#stale-tables)) |
| `defender-for-cloud` | optional `severity`: the least severe counted, `high` (the default), `medium` or `low`, as `ldo azure recommendations --severity` takes it | reads each subscription's secure score, plans and failing recommendations in Defender for Cloud, changing nothing; anything failing at that severity or above needs a look, as does a subscription it cannot read, or none to read, which never counts as finding none (see [Defender for Cloud](#defender-for-cloud)) |
| `cases` | optional `show`: `sla` (the default), the open cases overdue or due within a day; `unassigned`, the open cases with no owner; or `open`, every open case | reads Defender XDR's cases, as the Cases page does, changing nothing, and lists the open ones asked for, the most urgent first; any case listed needs a look (see [Cases](#cases)). Its table: Case, Status, SLA, Due, Severity, Owner, Incident, Updated |
| `pivot` | `type`: `ip`, `hash` or `user`, what it looks for; `indicators`: the placeholder of one of the runbook's inputs of that kind, such as `"{ip}"`; `use`: columns of steps before it, as a hunt takes them; at least one of `indicators` and `use`; optional `window`: `7d` (the default), `30d`, `24h` or `1h` | looks for the indicators in every advanced hunting table with a column for them, as the Pivot page does, changing nothing; any sighting needs a look (see [Pivot on indicators](#pivot-on-indicators)). Its table: Indicator, Table, Column, Events, First seen, Last seen |
| `device-checks` | `devices`: a list of up to 200 device names, or placeholders of the runbook's `device` inputs, such as `"{device}"`; `use`: columns of steps before it, as a hunt takes them; at least one of `devices` and `use`; optional `checks`: a list of `entra`, `defender`, `active`, `intune`, `compliant` and `antivirus`, each once (every one when not given) | checks each device as the Device checks page does, changing nothing; any failed check needs a look (see [Device checks](#device-checks)). Its table: Device, Check, Result, Detail, a row for each check a device failed or couldn't be checked on |
| `incident` | `incident`: one of the runbook's `incident` inputs, in braces, such as `"{case_id}"` | reads the incident whose number is given at Run, and its alerts, changing nothing: a row for each alert, most severe first, with its devices and users; an incident not resolved needs a look (see [Reading an incident](#reading-an-incident)). Its table: Alert, Title, Severity, Status, Source, Devices, Users, Created |
| `detections` | optional `status`: `auto-disabled` (the default), `disabled` or `any`, either of the two | lists the custom detection rules that are off, by name, changing nothing: those Defender turned off itself, those turned off by hand, or both; any it lists needs a look (see [Detection rules and Conditional Access](#detection-rules-and-conditional-access)) |
| `conditional-access` | optional `window`: `7d` (the default), `30d`, `24h` or `1h`; optional `state`: `enabled`, `report-only`, `disabled` or `any` (the default) | lists the Conditional Access policies in that state created or modified in the window, the latest first, changing nothing; any it lists needs a look (see [Detection rules and Conditional Access](#detection-rules-and-conditional-access)) |
| `http` | `api`: the id of one of the settings file's `apis`; `path`: the path under its base URL, which may name the runbook's inputs; optional `query`: parameters by name, each value text that may name the runbook's inputs, `{date}` or `{runbook}`; optional `rows`: where the list is in the response, such as `items`; optional `columns`: a list of up to 12 field names; optional `expect`: `none` or `some` | sends one GET request to the API and lists the rows in the response, changing nothing; a step that finds what it did not expect needs a look (see [HTTP requests](#http-requests)) |
| `manual` | `instructions`: text, one string or a list of lines, of up to 2,000 characters; optional `link`: an `https` address | shows the instructions and waits for your answer, Done, Found something or Skip, changing nothing (see [Manual checks](#manual-checks)) |
| `jira`    | `issue`: an issue key; optional `comment`: text of your own, one string or a list of lines, that goes above the results; optional `results`: `false` to leave out what the steps found, when `comment` is then required; `after` names the steps it records | adds the comment and what those steps found to the issue as one comment (see [A Jira step's own text](#a-jira-steps-own-text)) |
| `jira-issue` | `project`: a project's key; optional `type`: the kind of issue as the project names it (`Task` when not given); optional `summary`: one line (the runbook's name when not given); optional `description`: text, one string or a list of lines, that goes above the results; optional `results`: `false` to leave out what the steps found; optional `once`: `day` (the default) or `open`; optional `priority`: a priority's name as the issue type has it (the project's default when not given); optional `assignee`: `me`, `unassigned` or a person's Atlassian account ID (the project's default when not given), with optional `assignee_name` beside an account ID; optional `labels`: up to 10 words with no spaces; `after` names the steps it tells of | raises a new issue in the project with what those steps found, once a day or only while none is open (see [Raising a Jira issue](#raising-a-jira-issue)) |
| `pim-read` | none                                                        | reads your roles in Azure, Entra and groups, changing nothing, and fails naming any area it cannot read |
| `jira-check` | none                                                      | asks Jira who the kept token reads as, changing nothing, and fails when there is none or it is refused |

A runbook runs on the profile that is open. One made for a single tenant names it on its sign-in:
`"profile": "contoso-soc"`. Run with another profile open, the sign-in fails saying which profile
the runbook is for, and every step that waits for it is skipped, so nothing is read or changed in
the wrong tenant. A step that does not wait for the sign-in still runs, so list the sign-in in
`after` (the builder always does). Without a `profile` the runbook runs on whichever profile is
open. The name is compared as written, capitals included.

A hunt that is a check says what it expects: `"expect": "none"` for a query where any row is a
finding (a new local administrator, a device with protection off), `"expect": "some"` for one
where no rows means something stopped reporting. A step that finds otherwise still does its part,
so the steps after it run, but it is marked amber with "Warning", its summary says what it
found against what it expected, and that summary is what the `jira` step records. The run's
summary counts the steps to look at.

An incidents check asks Graph to filter what it can: the window (on when each incident was
created, or when it was last updated with `"by": "updated"`), the status, the severity and, with
`"owner": "me"`, the account the profile signs in with, whose user principal name it reads from
Graph first. A profile that signs in as an app has no such account, so that step fails saying so.
Graph has no filter for an incident with no owner or for the services its alerts come from, so
`"owner": "unassigned"` and `sources` are applied in the app to what Graph sends: the step reads
every incident the other filters let through, and a wide window over a busy queue reads more.
`"window": "any"` reads the open queue however old each incident is; it is for open incidents
only. The step's request, on its panel, lists each filter set.

The `jira` step adds its comment every time the runbook runs, whatever comments the issue has
already, so the issue shows every run, a second run the same day with the same findings included.
It follows the rules every change in the app follows: it reads the issue's comments first, and the
comment is sent once, never again on a timeout. **Re-run failed steps** never adds it twice: when
Jira gave no clear answer to the first try (none at all, or a server error), the re-run reads the
issue first, and a comment that says the same and wasn't there before is that try, so nothing more
is sent and the step says the comment was added on the previous attempt. A comment Jira took whose
answer couldn't be read counts as added.

One check that fails does not lose the record. The step runs once any check it records has
succeeded. The comment has a heading with the runbook's name and the day, then a paragraph for
each check, its name in bold, saying what became of it: what it found; "partial results" before
what it found, for one that could read only part of what it should; "failed" and the reason, as
the run page words it (never a token); "cancelled"; "skipped because an earlier step didn't
succeed"; "disabled on this device"; or "condition not met"; for a manual check, your answer,
"done", "found something" or "skipped", with your note under it (see [Manual checks](#manual-checks)).
Under a check that found rows, the
first 20 are a table, a header row of its columns over a row each, and "and 4 more" counts the
rest; a check that didn't succeed has no table. The totals end it, counting the checks that
succeeded ("Checks: 2 of 3. Findings: 4."). The day is today in the time zone chosen in Settings
(Times), not the UTC day, unless that is the one chosen. A record made while a check failed, was
cancelled or was skipped ends with a warning, and its summary says how many:
"Added comment to OPS-123. Checks: 2 of 3. Findings: 4. 1 check didn't succeed." When no check it
records succeeded, it is skipped, as any step is. **Re-run failed steps** makes the record again
once a check it records succeeds: a `jira` step adds a new comment with every check in it, the
first left as it was.
With `"results": false` the step records no check: it runs only once every step it waits for
succeeded (or was turned off, or not needed), as any step does, and its summary says what it did
without counting checks. The comment is kept to a length Jira takes: a value over 300
characters is cut and ends "...", and rows there is no room for are counted, not listed. A value
is only ever text in its cell, on one line: a link, a mention or markup in it is sent as the
characters it is. A run cancelled while the comment was being sent keeps it, since Jira took it;
cancelled before, nothing is sent and the step shows as cancelled.
It needs an Atlassian profile, as the Jira page shows. On a computer with none, the `jira` and
`jira-check` steps stand in: they send nothing and pass needing a look, so the rest of the team's
runbook still runs for someone without Jira, who can turn the step off. The same goes for
`jira-issue`.

## Raising a Jira issue

Where `jira` comments on one issue kept for the purpose, `jira-issue` raises a new one, for
something to be followed up:

```json
{ "id": "raise", "kind": "jira-issue", "after": ["fixes", "processes", "events"],
  "only_if": { "found": "some" },
  "project": "SOC", "type": "Task",
  "summary": "Review hunt results for {device}",
  "description": ["The hunts found results for {device}.", "Review the results below, then update or isolate the device."],
  "priority": "High",
  "assignee": "712020:aaaaaaaa-0000-0000-0000-0000000000a2", "assignee_name": "Sam Patel",
  "labels": ["device-review"] }
```

Its summary is the `summary` written, its placeholders filled in (see
[A Jira step's own text](#a-jira-steps-own-text)), or the runbook's name when there is none. When
the runbook asks for something at Run and the summary names none of it, what was given goes after
it in brackets, so that one device's issue is told from another's: "Device investigation
(lt-con-0142)". Once a day, the day goes at the end: "Device investigation (lt-con-0142),
2026-12-17", unless the summary has `{date}` itself. The day is today in the time zone chosen in
Settings (Times), as the `jira` step's is. A summary too long for Jira's 255 characters is cut:
what was given keeps at least 64 characters of each value, each cut ending "...", and the day is
never cut, since it is what tells one day's issue from the next.

Its description is the `description` written, its placeholders filled in, and under it what the
steps it waits for found, laid out as the `jira` step's comment is: the heading, a paragraph for
each check with its name in bold, the first 20 rows of each as a table, and the totals. As with a
comment, a check that fails is listed with the reason, the issue is still raised with what the
others found, and the step ends with a warning.
`"results": false` leaves the results out, and with no `description` either the issue has none;
such a step waits for every check, as any step does. It gets the label `ldo-runbook` as well as its
own.

`once` says when a new issue is raised. `day`, the default, raises one a day: an issue with the
same summary raised by the app today is left alone, open or done. `open` raises one only while
none is open: an issue with the same summary that is not done is left alone, whenever it was raised,
and once it is done the next run raises another. With `open` the day is not added to the summary,
so a written summary with no placeholders raises one issue at a time for the runbook.

`priority` is a priority's name as the issue type has it, such as `High`; left out, Jira gives the
issue the project's default. `assignee` is `me` (the account the API token is for), `unassigned`,
or a person's Atlassian account ID, as the builder picks it from the people who can be assigned the
project's issues; left out, Jira assigns it as the project does. `assignee_name` is the person's
name, kept beside an account ID only so the builder can show it before its list is read.

It follows the change rules. It reads the project first: a `type` the project does not have stops
the step, naming the kinds it has. It reads the issue type's create screen next, and stops, saying
what to do, when the type requires a field a runbook can't set (anything but the summary, the
description, the priority, the assignee and the labels) and Jira has no default for it, has no
labels, has no priority of the name given or none at all, takes no assignee or description and
one is given, or requires a description, a priority or an assignee the step leaves out. Then it
reads the issues with `ldo-runbook` in the project, and one with the same summary is left alone, as
`once` says, and the step names it. The issue is sent once, never again on a timeout: when Jira did
not answer, run the step again, and it finds the issue if Jira made it: **Re-run failed steps**
after a check failed finds today's issue too, and leaves it as it was, so what the check found on
the re-run isn't added to it. When Jira made the issue but its key couldn't be read from the
answer, the step ends with a warning to find the issue in the project before running it again.
To raise one only when something was found, give the step `only_if`
naming no step, which asks about every check it waits for: `{ "found": "some" }`, or
`{ "needs_look": true }` for any check with a warning (see [Only if](#only-if)). The builder starts a
new step on the second. Without it, an issue is raised every day the runbook runs.

The made-up tenant's "Device investigation" ends with one: it raises a Task in SOC when any of its
three hunts found something, with a summary and a description of its own, a priority of High and
Sam Patel as the assignee. Its SOC project's Incident type requires a team, which a runbook can't set, so a step that
picks it shows the message.

## A Jira step's own text

A `jira` step's `comment` and a `jira-issue` step's `summary` and `description` are text of your
own. A comment or a description is one string, or a list of lines as a query is; a summary is one
line. Each goes above what the steps found, and each may name, in braces, what the runbook asks for
at Run and two more: `{date}`, the day the step runs in the time zone chosen in Settings
(`2026-12-17`), and `{runbook}`, the runbook's name. `"Checked {device} on {date}."` is sent as
"Checked lt-con-0142 on 2026-12-17.". An optional input left empty is filled with nothing. An
input named `date` or `runbook` is the input. Any other name in braces stops the runbook from
being read, naming it: it is far more often a typo than text.
A comment or a description is up to 10,000 characters, with no control characters but tabs and
line breaks; a value filled in that takes it past that is cut, ending "...".

After changing a runbook, **Reload settings** in the command palette (Ctrl+K) picks the change
up without closing the app.

Everything is checked as the file is read, and a problem names the key in full, such as
`runbooks.windows-11-daily-checks.steps[3].issue`. Runbooks that cannot be used are replaced by
one page, Team runbooks, which says what was wrong, where the file is and what a runbook looks
like; the profiles' own pages open either way. A settings file with no runbooks has no such page:
make your own on the My runbooks page.

## Stale tables

An `ingestion` step asks the workspace's `Usage` table, which holds one record for each table for
each hour something arrived, so it is cheap and never reads the tables themselves. That has two
consequences, the same as for `ldo logs ingestion`. A table that received nothing in the whole
window is not listed, since nothing says it exists: the window is 30 days unless you say
otherwise, long enough for a table that went quiet last week to show, as quiet. And `Usage` itself
arrives up to an hour or so behind, so a table quiet for less than a couple of hours is no sign of
anything. Each table's row says when it last received data (to the hour), how long it has been
quiet, how much it received (in GB of 1000 MB) and how much of that is billable, and which
solutions send it. It needs Log Analytics Reader on the workspace, as a hunt there does. A step
with no workspace, on a profile with none, fails saying where to give one.

## Defender for Cloud

A `defender-for-cloud` step reads the profile's own subscription when it names one, and otherwise
every subscription the sign-in sees in the profile's tenant, as `ldo azure secure-score`,
`recommendations` and `defender-plans` do without `--subscription`. For each it reads, side by
side, the secure score, the controls, the recommendations and the plans. Its table lists the
recommendations failing at the severity asked or above, High first, and the resource each is
about (at most 500 rows; the summary counts them all). Its facts give each subscription's score
and which plans are on.

It is there to put Defender for Cloud beside the rest of a morning's checks, not to copy its
portal: a failing High recommendation marks the run for a look, and the `jira` step can record
it. A subscription it cannot read (it needs Security Reader, or Reader) says why, and the others
are still counted. A subscription with more than 20,000 assessments has only the first 20,000
read, and says so.

## Cases

A `cases` step reads every case the sign-in can see, as the Cases page does, and needs what that
page needs (see [Cases](cases.md#what-it-needs)). A case is open unless its status, one of the
tenant's own, starts with Closed or Resolved. By default, or with `"show": "sla"`, it lists the open
cases overdue or due within a day: those whose due date has passed or is within a day, and those
with a service level breached, at risk (as the Cases page marks it) or breaching within a day. A
service level paused or completed is not counted. `unassigned` lists the open cases with no owner,
and `open` every open case, so that step needs a look whenever any case is open. The default is
the one that lists only what needs doing: on a clean day it lists nothing.

The worst service level comes first, then the soonest due date or breach, then the latest changed,
500 rows at most (the summary counts them all). A row's SLA says how its worst service level
stands, as the Cases page says it ("Breached 1 h 10 min ago", "At risk: 22 min left"); its Severity
is the incident's severity, or the priority of a case a person made; its Incident is the incident's
number, empty for a case a person made. The row of a case Defender made for an incident leads to
the incident's page in the Defender portal, as an incidents check's rows do.

## Pivot on indicators

A `pivot` step looks for IP addresses, file hashes or users everywhere Defender XDR's advanced
hunting holds them, as the Pivot page does (see [Pivot](pivot.md)): one query over every table
with a column for them, written so that a table or column the tenant lacks does not fail it. It
looks for what the runbook's input of that kind was given at Run, the values of columns of steps
before it, or both:

```json
{ "id": "users", "kind": "pivot", "after": ["sign-in"], "type": "user", "window": "24h",
  "use": [{ "step": "incidents", "column": "Users", "as": "incidents_Users" }] }
```

Each value is checked as the Pivot page checks it before it goes into the query: an IP address, an
MD5, SHA-1 or SHA-256 hash, or a user principal name such as `alice@contoso.example` (an account
name alone, which a `user` input takes, is not enough here). A value typed at Run that is not of
the kind stops the step, saying why, before anything is sent; one from a step before it is left
out, and counted. Each is looked for once, whatever its case, the first 1,000. With nothing to look
for (an optional input left empty, and steps before it that gave nothing) the step ends **Condition
not met**, saying so, and sends nothing.

A sighting needs a look, since that is what the step is for: the indicator has been in the tenant.
The step's panel names the indicators seen nowhere, the tables and columns this tenant doesn't
have, and how many tables it searched; with none of the tables to search, it never counts as
finding none. It is a hunt through Graph, so it needs what a hunt needs, and counts against the
tenant's hunting quota.

## Device checks

A `device-checks` step checks devices as the Device checks page does (see
[Devices](devices.md#checking-a-list)): in Entra ID and enabled there (`entra`), onboarded to
Defender for Endpoint (`defender`) and active there (`active`), enrolled in Intune (`intune`) and
compliant (`compliant`), and with Defender Antivirus up to date (`antivirus`), every one unless
`checks` names some. Its devices are those `devices` names, what the runbook's `device` inputs were
given at Run, the values of columns of steps before it, or all three:

```json
{ "id": "check", "kind": "device-checks", "after": ["sign-in"], "devices": ["{device}"],
  "use": [{ "step": "alerts", "column": "Device", "as": "alerts_Device" }], "checks": ["entra", "defender", "compliant"] }
```

Each device is checked once, whatever its case, the first 200. A name the runbook gives, or one
typed at Run, that is not a device name stops the step, saying why, before anything is read; a
value from a step before it that is not one is left out, and counted. With nothing to check, the
step ends **Condition not met**, saying so, and reads nothing. Its table has a row for each check a
device failed (Failed) or couldn't be checked on (Couldn't check), with what the Device
checks page says of it, so a Jira record lists only what needs doing; the summary says how many
devices passed every check. A failed check needs a look.

Each service is read on its own: Entra ID, Defender for Endpoint, Intune, and advanced hunting for
the antivirus. One that refuses the sign-in leaves the other checks standing: the panel names the
checks it couldn't make and why, the summary says which, and the step never counts as finding none.

## Reading an incident

An `incident` step reads one incident from Defender XDR's queue, Sentinel's included: the one
whose number is typed at Run. It is for a runbook that starts from an incident, such as triage:
the number is asked for once, and the step reads the incident and its alerts, so the hunts after
it can look at its devices and users (see [Giving a hunt what a step before it
found](#giving-a-hunt-what-a-step-before-it-found)).

```json
{
  "incident-triage": {
    "name": "Incident triage",
    "inputs": [{ "as": "case_id", "kind": "incident" }],
    "steps": [
      { "id": "sign-in", "kind": "sign-in" },
      { "id": "incident", "kind": "incident", "after": ["sign-in"], "incident": "{case_id}" },
      { "id": "logons", "kind": "hunt", "after": ["sign-in"],
        "use": [{ "step": "incident", "column": "Devices", "as": "devices" }],
        "query": ["DeviceLogonEvents", "| where DeviceName in (devices)"] }
    ]
  }
}
```

Its table has a row for each alert, the most severe first and then the newest (at most 500 rows;
the summary counts them all), and each row leads to the alert's page in the Defender portal. Its
facts are the incident's own: its title, severity, status, owner, classification and
determination, the incident it was merged into when it was, and a button that opens its page in
the Defender portal. The number is checked as the field at Run checks it, digits alone, before it
goes into the request. A resolved incident passes; any other needs a look, since it is still being
worked on, or was merged into another. A number no incident has fails, saying to check it and that
the profile signs in to the incident's tenant. It needs what an incidents check needs. An optional
`incident` input left empty skips the step.

## Detection rules and Conditional Access

A `detections` step reads the custom detection rules, as the Detections page does, and lists
those that are off. By default it lists those Defender turned off itself (auto-disabled), which it
does to a rule whose query keeps failing, so the rule stops raising alerts without anyone choosing
that. `"status": "disabled"` lists those turned off by hand, and `"status": "any"` both. A row has
the rule's name, status, severity, the title of its alerts, when and by whom it was last modified,
and its id. Graph no longer says why a rule was turned off or when it last ran, so the step can't
either: a note says to fix each auto-disabled rule's query before turning it on again.

A `conditional-access` step reads the tenant's Conditional Access policies, as the Conditional
Access page does, and lists those created or modified in its window, the latest first, with each
policy's state, when it was modified and created, and its id. `state` keeps those in one state,
such as a policy left in report-only, or one turned off. A policy never modified counts from when
it was created.

Both expect none, so anything listed needs a look, and **Open Detections** and **Open Conditional
Access** open their pages to act on it.

## HTTP requests

An `http` step reads from an API your team runs, such as a CMDB or a change calendar, with one GET
request, and lists what it returns as the step's table: the day's changes at a site, say, for a
hunt to look at the devices they name. The API is named in the settings file under `apis` (see
[APIs](settings.md#apis)), with its base URL and how it is signed in to. Its password or token is
set on the Settings page and kept in Windows Credential Manager, never in a runbook or the settings
file.

```json
{ "id": "changes", "kind": "http", "name": "Changes today",
  "api": "cmdb", "path": "v1/changes",
  "query": { "date": "{date}", "site": "{site}" },
  "rows": "items", "columns": ["id", "title", "device", "owner", "window", "risk"],
  "expect": "some" }
```

- `api` is the id of one of the settings file's `apis`. A runbook that names one the file doesn't
  have still opens: the step fails saying so, and sends nothing.
- `path` goes after the API's base URL: segments separated by `/`, up to 1,000 characters, with no
  empty segment, no `.` or `..` segment however it is escaped, no `\`, `?` or `#`, and no scheme.
  It may name the runbook's inputs, such as `v1/devices/{device}`. Each segment is escaped on its
  own, so a value stays in its segment: one with `/`, `\`, `%`, `?` or `#` in it, or one that is `.`
  or `..`, stops the step before anything is sent.
- `query` gives up to 20 parameters by name. A name has letters, digits, `_`, `.`, `-`, `[` and
  `]`, and may start with `$` (as `$top` does). A value is up to 1,000 characters on one line and
  may name the runbook's inputs, `{date}` (today as `2026-12-20`, in the time zone chosen in
  Settings) and `{runbook}`. Each value is escaped as it is sent. A parameter whose value names only
  inputs left empty at Run is left out. A name a secret goes by (`token`, `api_key`, `password`,
  `sig` and the like) is refused: a secret is never written in a runbook or sent in an address,
  which a server's logs keep.
- `rows` is where the list is in the response: field names with dots between, such as `items` or
  `data.items`. Left out, the response is the list.
- `columns` names up to 12 fields of each row to show, in order, each a name or a path such as
  `owner.name`. Left out, the table has the first row's fields that hold text, a number, true or
  false, up to 12. A field holding an object or a list is shown as compact JSON.
- `expect` is `none` or `some`, as a hunt's is.

Only the runbook's inputs, the day and the runbook's name go into a request, never what an
earlier step found: a value read from a tenant or another API could hold anything, and it would
leave in an address. To look further at what an `http` step found, give its columns to a hunt
with `use` (see [Giving a hunt what a step before it found](#giving-a-hunt-what-a-step-before-it-found)).

The request is a GET with no body, sent over https to the API's base URL and nowhere else, signed
in to as the settings file says: Basic with the user and the password, a bearer token, or nothing.
A redirect is never followed: the step fails saying where the API pointed (without its query), so
a password or token never goes to another address. Like every read, it is sent again when the API
doesn't answer or answers 408, 429, 500, 502, 503 or 504, and waits as long as the API asks. A 401
or 403 says to check the password or token in Settings, or the account's access; a 404 names the
path. A request refused with a 401 isn't sent again, so a wrong password counts as one failed
sign-in, not two, towards locking the account.

What the API returns is the step's result:

- a list is its table, the first 500 rows, and the summary counts them all ("CMDB returned 3
  rows."); a list of values rather than objects is one column, `value`;
- one object is shown as its fields, up to 30, with no table;
- any other JSON, or text that isn't JSON, is shown as it is, up to 4,000 characters;
- an empty response, or bytes that aren't text, is said so.

Only a list has rows, so only a list counts for `expect`, a condition's `found`, a Jira record's
table and `use`. The step's panel shows the request (GET and the address), the status and the
rows, never a header. The password or token is never in the step's result, the run report, a
span, an error or a log.

The builder's **HTTP request** block writes the same: its **API** is picked from the settings
file's `apis`, never typed, **Add parameter** adds a line to the query, and the placeholders it can
use are listed under it. It waits for nothing, since it signs in to its own API, so it runs as the
run starts, and a Jira record after it waits for it and includes its table. **Run step** on its card
sends the request on its own and shows the rows under the card.

Headers of your own aren't supported yet, so an API that takes an API key in a header of its own
(such as `X-API-Key`) can't be read: only Basic and bearer tokens. Nor is any method but GET, or a
request body.

## Manual checks

A `manual` step is a check you make by hand, such as reading the team's phishing mailbox, kept in
the runbook with the rest so that it is done each time and its answer is recorded with theirs:

```json
{ "id": "mailbox", "kind": "manual", "name": "Phishing mailbox",
  "instructions": ["Open the SOC phishing mailbox and review the reports received today.",
                   "Note any report that needs follow-up."],
  "link": "https://outlook.office.com/mail/" }
```

`instructions` is text, one string or a list of lines, of up to 2,000 characters with no control
characters but tabs and line breaks. `link` is optional: an `https` address with no user name or
password, checked when the file is read. The builder's **Manual check** block writes the same,
and says what is wrong as you type.

When its turn comes, the step waits for you. Its box in the diagram says **Action required**, a
line above the diagram names it (a screen reader reads that line out), its panel opens with the
instructions and **Open link**, and a note in the corner says so while you are on another page.
Answer on its panel:

- **Done**: it succeeds, and its result is your note, or "Done." without one.
- **Found something**: it succeeds with a warning, and its result is your note, which is
  required: it is what the next shift and the Jira record act on.
- **Skip**: it shows **Skipped**, and the steps after it run, as they do after a step whose
  condition was not met.

The note is your own text, up to 2,000 characters. It goes to the step's result (kept with the
run on this computer, as every step's result is), the run report and a Jira record, and nowhere
else: a span or a measurement never holds it. In Jira it is sent as plain text, a paragraph a
line, so it is never a link, a mention or formatting.

The steps that don't wait for it run while it waits, and **Cancel run** ends the wait: the step
shows as cancelled, and **Re-run failed steps** asks again. A re-run keeps a check you answered,
skipped included. The builder makes a manual check wait for nothing, so it asks as the run starts
while the rest run, and an Add Jira comment or Create Jira issue step after it waits for it and
records your answer: "Phishing mailbox: done.", "found something." with your note under it, or
"skipped.". One that found something counts as one finding in the totals; one skipped isn't
counted as run, and is no warning. A step can run only if it ended with a warning, or without one
(`needs_look`, see [Only if](#only-if)): Found something is a warning, and a check skipped is
left out, as a step not needed is. Checks before it counts it.

A runbook with a manual check is never run by itself on a schedule (see [Scheduled runbooks](#scheduled-runbooks)).
The step's span covers the wait, from when it asks to your answer (see
[Telemetry](telemetry.md#what-a-span-holds)).

## Checking access first, and turning a step off

Every step checks where you stand before it does anything. A `pim` step reads your roles first:
a role active already, whether activated or assigned for good, is left alone and the step
passes. If you hold no role of that name there at all, active or eligible, nothing is sent and
the step passes needing a look, so the steps after it run with the access you already have; a
hunt you cannot run then says so itself. A role whose policy requires ticket information takes
its ticket number from the step's `ticket` (and `ticket_system`, if your policy asks for it): a
step without one fails before sending anything, saying to add one. A ticket number changes from
one run to the next, so a runbook kept for every morning needs it updated, or the role activated
on the PIM page.

PIM can take a request and still be setting the role up a moment later. When it answers that
way, the step reads your roles again after 5 seconds and after 20 more, and passes once the role
is active. If it still isn't, the step fails saying the activation is in progress, and the steps
after it are skipped: choose **Re-run failed steps** a minute later. A run, or a re-run, that
finds your own activation of the role still in progress sends no second request. The time a role
ends is said in the time zone chosen in Settings, with its offset ("ends 09:30 UTC+01:00").

One runbook serves the whole team, but not everyone needs every step: someone with standing
access has no use for the PIM step. Right-click a step in the diagram, or use the button beside
its name, and choose **Disable on this device**. A turned-off step is greyed, a run passes over it, and
the steps after it run as if it had done its part. It is your choice on this computer only, kept
in `steps-off.json` beside the runs kept; the team's runbook in the settings file is never
changed. **Enable** undoes it, and after a run, a step turned back on is left over: when the run
has a failed or cancelled step, **Re-run failed steps** runs it with them. The run's summary and
the runs kept say how many steps were turned off, and when every step was, that no steps ran.

## What a profile's sign-in reaches

A profile that signs in with the Azure CLI reaches less than one with browser sign-in and an app
registration (see [Profiles](profiles.md#the-azure-clis-sign-in)). A runbook's page says so before
a run: a line above **Run** names the steps the open profile's sign-in can't run, with what to do
(open a profile with browser sign-in, or select the step, then **Disable on this device**), their
boxes in the diagram are marked, and a step's panel says why, in the words its reader gives when
it is refused. Nothing is stopped: Run runs every step, and the service decides. In My runbooks
each step's card and its box in the workflow say the same, judged by the profile the runbook's
Sign in step names, and so do the steps to add; they never stop Save.

| kind | Azure CLI sign-in | browser sign-in |
|---|---|---|
| `pim`, `area` `azure` | runs | runs, with Azure Service Management |
| `pim`, `area` `entra` or `groups` | can't run: the Azure CLI's token doesn't carry PIM's Graph permissions | runs, with the permissions in [Profiles](profiles.md#a-browser-sign-in-with-an-app-registration) |
| `pim-read` | can't run: it reads Entra roles and groups too, and fails when an area can't be read | runs |
| `hunt`, without a `workspace` | can't run: hunting in Defender XDR needs `ThreatHunting.Read.All`; select a workspace, or use browser sign-in | runs, with `ThreatHunting.Read.All` |
| `hunt`, in a `workspace` | runs | runs, with Log Analytics API |
| `incidents`, `incident` | can't run: reading incidents needs `SecurityIncident.Read.All` | runs, with `SecurityIncident.Read.All` |
| `alerts`, `source` `all` | can't run: reading every service's alerts needs `SecurityAlert.Read.All` | runs, with `SecurityAlert.Read.All` |
| `approvals` | reads Azure role requests only; Entra roles and groups are said not to be read | runs |
| `detections` | runs only if an admin has consented to `CustomDetection.Read.All` for the Azure CLI app; its panel says so, and it isn't named with the steps that can't run | runs, with `CustomDetection.Read.All` |
| `conditional-access` | can't run: reading Conditional Access policies needs `Policy.Read.All` | runs, with `Policy.Read.All` and an Entra ID P1 licence |
| `alerts` from Defender for Endpoint, `devices`, `expiry`, `ingestion`, `defender-for-cloud` | runs | runs |
| `cases` | runs only if an admin has consented to `CaseManagement.Read.All` for the Azure CLI app; its panel says so, and it isn't named with the steps that can't run | runs, with `CaseManagement.Read.All` |
| `pivot` | can't run: it hunts in Defender XDR, which needs `ThreatHunting.Read.All` | runs, with `ThreatHunting.Read.All` |
| `device-checks` | makes the Entra ID and Defender checks only: Intune, Compliant and Antivirus up to date can't be checked, and a step with only those can't run | runs, with what the Device checks page needs |
| `jira`, `jira-check`, `jira-issue` | the Atlassian profile's API token, whatever the Microsoft sign-in | the same |
| `http` | the API's own password or token, set in Settings, whatever the Microsoft sign-in | the same |

Nothing is said for a profile with browser sign-in: what it reaches is what its app registration
was given, which the app learns only by asking. A step refused still says, in its panel, which
permission and which role it needs, for the way its profile signs in.

A runbook's Sign in step asks for a token for each service its steps use (Microsoft Graph, Azure
Resource Manager, Defender for Endpoint, Log Analytics, Key Vault), without you, as the run
starts; a step disabled on this device asks for nothing. Its request panel lists them. When the
Azure CLI can't give one without you, as it may for Defender for Endpoint until you run
`az login --scope https://api.securitycenter.microsoft.com/.default`, the step fails naming the
service, and the steps after it wait. **Sign in** in the header runs that `az login`, with
`--scope` for the service, one service at a time; then select **Re-run failed steps**. A run never
starts `az login` itself. A service the tenant doesn't have, or one that can't be reached for a
reason a sign-in can't change, is left to the step that uses it.

A role a `pim` step activated can take a while to reach every service. A step refused (403) later
in the same run says so before its own hint: try again later with **Re-run failed steps**. No time
is promised, and nothing else changes.

## Only if

A step can run only when steps before it ended a certain way: hunt deeper only if the alerts
check found some, or raise a Jira issue only if any check found something.

```json
{ "id": "deep", "kind": "hunt", "after": ["sign-in"], "only_if": { "step": "alerts", "found": "some" },
  "query": "AlertEvidence | where Timestamp > ago(1d)" }
```

`only_if` names the steps it asks about, each of which must come before it, in one of three ways:

- `"step": "alerts"`: one step.
- `"steps": ["incidents", "alerts"]`: two or more.
- neither: every step it waits for, its `after`. On a `jira` or `jira-issue` step, whose `after` is
  the checks it records, `"only_if": { "needs_look": true }` runs it only if any of them ended with
  a warning.

And it asks one of:

- `"found": "some"` or `"found": "none"`: whether the steps' tables have any rows. Only a step that
  lists rows can be asked this: a hunt, an `incident` step, an `http` request, or an `incidents`, `alerts`, `devices`,
  `expiry`, `approvals`, `ingestion`, `defender-for-cloud`, `detections`, `conditional-access`,
  `cases`, `pivot` or `device-checks` check. A step that could not read everything never found
  none, since what it could not read may hold rows: an area, a vault or a subscription it could
  not read, an alerts check that stopped at 1,000, partial results from Log Analytics, no
  subscription to read, a pivot with no table to search, or a device check that couldn't make a
  check. Its summary says so, and it ends with a warning.
- `"needs_look": true` or `false`: whether the steps ended with a warning. Any step can be
  asked this, a manual check included: Found something is a warning.

Of several steps, `"found": "some"` and `"needs_look": true` say yes when any of them found rows or
ended with a warning. `"found": "none"` and `"needs_look": false` say yes only when none did and
each of them gave an answer: one that failed, was cancelled, was skipped or read only part of what
it should makes them say no, since what it would have found isn't known. A step turned off, not
needed by a condition of its own, or a manual check skipped, is left out; with none left, the
answer is no.

The step waits for the steps it asks about, whether `after` names them or not. When the answer is
no, the step shows **Condition not met**, greyed, and says what it runs only if: nothing is sent, and the
steps after it run as if it had done its part, as they do for a step turned off. A step it asks
about that did not run (it failed, was skipped or turned off) never says yes. What a step runs
only if is shown first under "what it sends" on its panel, naming the step it asks about or
counting several ("Runs only if any of 4 checks has a warning"), and the run's summary and the runs
kept say how many steps were not needed. A re-run skips them again, since the condition has not
changed.

## Giving a hunt what a step before it found

A hunt can be given a column of a step before it, such as the devices the alerts check found, and
look deeper at just those:

```json
{ "id": "deep", "kind": "hunt", "after": ["sign-in"],
  "use": [{ "step": "alerts", "column": "Device", "as": "alerts_Device" }],
  "query": ["DeviceProcessEvents", "| where DeviceName in (alerts_Device)"] }
```

Each item of `use` names the `step`, which must come before it and list rows (a hunt, an
`incident` step, an `http` request, or an `incidents`, `alerts`, `devices`, `expiry`, `approvals`, `ingestion`,
`defender-for-cloud`, `detections`, `conditional-access`, `cases`, `pivot` or `device-checks`
check), one of its `column`s (for a check, one of those its table has; for a hunt, any its query
gives), and `as`: what the query calls the list, letters, digits and underscores, starting with a
letter or underscore, and not one of KQL's own words. A hunt takes up to five.

When the hunt runs, each list goes before its query as `let alerts_Device = dynamic([...]);`: the
column's values once each, empty ones left out, the first 1,000, each written as an escaped KQL
string. An incidents check's Devices and Users columns hold each incident's devices and users,
and an `incident` step's each alert's, shown apart by commas; given to a hunt, each device or user
is a value of its own, a name with a comma in it included. Nothing found in a tenant is ever pasted into the query's own text. A step that did not
run (not needed, or turned off) gives an empty list, and a column its table does not have stops the
hunt with the columns it does have. The hunt waits for each step it uses, whether `after` names it
or not.

Its panel says what it was given ("alerts_Device: 3 values from Alerts", or that values a
query cannot hold were left out) and shows the query as it was sent, lists and all. **Open in
Hunting** opens that query; before a run, it opens with each list empty. A hunt given lists is
offered on the Hunting page with them empty too.

A `pivot` or `device-checks` step takes `use` as a hunt does, with the same keys, up to five, and
the same checks, and waits for each step it uses. It looks for, or checks, each value of the
columns: a value that is not of its kind (an IP address, a hash or a user principal name, or a
device name) is left out, and counted. `as` names the list in what its panel says it was given, and
must not be the name of one of the runbook's inputs.

## Asking for something at Run

A runbook can ask for something before each run, such as the device to look into, and give it to
every hunt by name:

```json
{
  "look-into-a-device": {
    "name": "Device investigation",
    "inputs": [{ "as": "device", "kind": "device" }, { "as": "ip", "kind": "ip", "optional": true }],
    "steps": [
      { "id": "sign-in", "kind": "sign-in" },
      { "id": "ran", "kind": "hunt", "after": ["sign-in"],
        "query": ["DeviceProcessEvents", "| where DeviceName =~ device"] }
    ]
  }
}
```

Each item of `inputs` has `as`, the name hunts call it (as for a list: letters, digits and
underscores, starting with a letter or underscore, not one of KQL's own words, and not a name a
hunt's `use` has), and `kind`, which says how what is typed is checked:

| kind       | takes |
| ---------- | ----- |
| `device`   | a device name: letters, digits and hyphens, with dots between parts (`lt-con-0142`, `web01.contoso.example`) |
| `user`     | a sign-in name, `name@domain`, or an account name alone, with no spaces |
| `ip`       | an IPv4 address in four parts, or an IPv6 address |
| `incident` | an incident number: digits alone |
| `hash`     | an MD5, SHA-1 or SHA-256 hash in hex, put in lower case as Defender's tables hold it |
| `text`     | up to 256 letters on one line |
| `note`     | up to 4,000 characters on several lines, a line break counting as one, with no control characters but tabs and line breaks |

`optional: true` lets a run start with it left empty. A runbook asks for up to five. An `incident`
input can also be read by an `incident` step (see [Reading an incident](#reading-an-incident)).

A note is your own words, such as a handover, and goes only where they do: a `jira` step's
`comment`, a `jira-issue` step's `description`, and the run report, each line as typed, as plain
text: nothing in it is read as formatting and no link is made from it. It is never given to a
hunt, nor put in an issue's `summary`, which is one line: a file whose hunt's query or issue
summary names one is refused when it is read, saying where. On the runbook's page its box takes
several lines and grows with them.

The runbook's page shows a field for each above **Run**, which says what is wrong as it is typed and
waits until each is filled in as it should be. When the run starts, each value goes before every
hunt's query as `let device = "lt-con-0142";`, an escaped KQL string, never into the query's own
text; one optional and left empty is `""`. Each hunt's panel says what it was given ("device:
lt-con-0142, as given at Run") and shows the query as sent. **Re-run failed steps** uses the
values the run started with, and the fields are locked while it runs. Change a field after the run
and Re-run isn't offered until it holds the same value again: the summary says so, and **Run**
starts again with the new values. Choosing the runbook from the
command palette opens its page, to fill them in. On the Hunting page, its hunts are offered with
each value empty, to fill in there.

## Taking a step's results further

A step opened under the diagram has buttons beside its name for what it found, and draws its
table as the Hunting page draws its results: each column as wide as its values, and the table
scrolling sideways when it is wider than the panel. Select a column's name to sort by it (again to
reverse it), type in **Find in results** to keep the rows that hold every word typed, and
right-click a value for **Copy value**, which copies it as the service gave it (a time in UTC). The
panel draws the first 50 rows, and says how many there are when there are more, but finding,
sorting, copying and saving take every row. **Copy table** above the table puts the rows on the
clipboard, tab-separated with the column names first, so they paste as a table into a spreadsheet,
a Jira comment or a handover note, and **Save as CSV...** saves them in a file named for the
runbook, the step and when the run began. Both take the rows the find box leaves, in the order
shown. **Open in Hunting**, on a hunt step, shows the Hunting page with the step's query, how far
back it looks and where it runs (the workspace, if the step names one), ready to run and change:
to see every row, or to follow a lead the runbook found. It works before a run too. The query that
was in the Hunting editor is not lost: if it was not kept, it goes with the earlier ones, with its
own window.

The rows of an incidents check lead to each incident's own page in the Defender portal. Select a
row (click it, or move to it with Tab and the arrow keys), then select **Open in Defender** above
the table or press Enter, or right-click any value in the row, which also offers **Copy link** to
paste the page into a ticket. The page is the address Graph gives for the incident, kept only when
it is https on the Defender portal of the profile's cloud (`security.microsoft.com`, or
`security.microsoft.us` for US Government; Azure operated by 21Vianet has none). Nothing a cell
holds is ever opened, however much it looks like an address. The rows of a cases check do the
same for a case Defender made for an incident. The rows of an `incident` step lead to each
alert's own page in the same way, and its incident's page is a button among its facts. The rows
of an alerts, devices, Defender for Cloud, detection rules, Conditional Access, pivot or device
check, or of an HTTP request, lead nowhere, nor does a case a person made: the app has no address for their pages that it
can check.

A value that leads to a page is a button. A Jira step's issue shows **Open SOC-1052**, which opens
the issue in your browser, and right-clicking it offers **Copy link**. Its address is the profile's
Jira site and the issue's key, checked before it goes in, and nothing else. Every other value in a
step's detail can be selected and copied.

A check that reads what a page of the app shows has a button to that page, to act on what it
found: **Open Incidents** on an incidents check, **Open Alerts** on an alerts check, **Open
Devices**, **Open Expiry**, **Open Approvals** (to approve or deny what is waiting), **Open
Detections**, **Open Conditional Access** and **Open PIM** on a step that reads your roles. Incidents, Alerts, Devices and Expiry open set as the
check was (its window, its severity, whether only open ones, how long a device has been quiet, its
vaults), with anything typed to narrow them cleared, and read again, so they show what the check
found. Where a page has no choice as narrow as the check's (Alerts has no last hour and no floor
below medium; Devices has 7, 30 and 90 days), it takes the next wider one, so it shows no less,
apart from a devices check of under 7 days, which opens on 7. The Incidents page has no owner,
service or last-updated choice, and no any time: it opens on an incidents check's severity and
status at its window (30 days for any time), every owner's from every service, so it may show
incidents the check left out, and leaves out open ones older than 30 days. Approvals,
Detections, Conditional Access and PIM open as you left them.

Once a run has finished, **Copy report** and **Save report...** beside the run button write it up
for whoever comes next, in Markdown: when it began and how long it took, how it went, a table of
every step with how it went and what came back (and what to do, for a step that failed), then
each table a step found, its first 50 rows. Paste it into a ticket, a chat or a handover note, or
save it as a `.md` file named for the runbook and when the run began. Each value in a step's table
is written as code, and every other line is escaped, so in GitHub-style Markdown nothing from the
tenant turns into a link (a URL, a `www.` address or an email address), a heading or formatting. A
row's page in the Defender portal is for the button alone, and is not in the report. A re-run of
what was left over belongs to the same report.

## Your own runbooks

The team's runbooks are written by hand in the settings file. You can also build runbooks of your
own on the **My runbooks** page, without writing anything:

- Drag a step from **Available steps** into the runbook, or choose it to add it after the step
  chosen (at the end, with none chosen). Drag a step's grip (the dots on its left) to move it,
  or use its arrows, which are off where the step has nowhere to go; the cross takes it out.
- A new runbook with no steps offers runbooks to **Start from**, under the line that says to drag
  a step in: **Morning check**, **Device investigation** (which asks for a device at Run),
  **Weekly check** and **Shift handover**, the shapes the demo's runbooks have. Each puts its steps
  in, not saved, with nothing of your tenant's chosen: the sign-in runs on any profile, and a PIM
  step's role, a Jira issue or project and a workspace are left to pick. A hunt is the library's
  hunt of the same id where the library has one (the team's own first), and otherwise is named
  for what it looks for with its query left to write. A name, description or input you had
  already typed is kept.
- **Duplicate**, beside the cross on each step's card, puts a copy straight after the step: a new
  id, the same settings, and its name followed by "(copy)". Its run condition and the columns it
  is given are kept while the step they ask about is before both, and dropped otherwise. A
  runbook's one sign-in can't be duplicated.
- A step taken out can be put back: the line above the steps says what was removed, with
  **Undo**, and so does a note in the corner. Undo puts the step back where it was, with its
  settings, and the steps that ran only if it, or were given its columns, ask about it again.
  Only the last step taken out can be put back, until another runbook is opened or started;
  a sign-in taken out can't come back once another is added.
- Everything on the page can be reached with the keyboard. A step's heading is a button that
  opens the step and closes it again, each of your runbooks on the left is a button that opens
  it, and each row of chips is a set of radio buttons, named for a screen reader with the row's
  label first ("Minimum severity: High").
- Choose a step to set it up: a sign-in's profile; a PIM step's role, reason and how long; a hunt's name, query,
  workspace, window and what it expects; an incidents or alerts check's window, least severity,
  open (not resolved, for alerts) or all, and what it expects; an incidents check's owner (Anyone,
  Unassigned or Me), its service sources (Any, or any number of them) and its Timestamp (Created or
  Last updated, the time its range is on), and Any time as a range while it reads open incidents; an expiry check's days ahead and
  whether it reads the enterprise apps too; a detection rules check's status (Auto-disabled,
  Disabled or Both); a Conditional Access check's time range and state (All, On, Report-only or
  Off); an HTTP request's API, path, query parameters, rows, columns and expected result; a Read incident step's Incident input; a Jira record's issue, its comment and whether the
  check results go in it; a raised issue's project, its issue type (Task until changed), its
  summary, its description, whether the check results go in it, when it is created, its priority,
  its assignee and its labels, apart by spaces. Each starts as a daily check
  would want it: an incidents check reads the last day's open high incidents and an alerts check the last
  day's high alerts not resolved, each expecting none, a devices check lists those not seen for
  30 days and expects none, a hunt (new, or from the Hunting page) expects no results, so what it
  finds is a warning, an expiry check looks 30 days ahead at the app registrations, a detection
  rules check lists the auto-disabled rules and a Conditional Access check the policies in any
  state changed in the last 7 days. A hunt read from a runbook keeps what it expects.
- A hunt's **From library**, at the top of its card, lists the hunts of the Hunting page's library
  (the team's own, then their runbooks') by name with what each is for. Picking one fills in the
  step's name, description, query, time range and workspace, to change like any other; a
  runbook's hunt comes as its step holds it, without the empty values Hunting declares for what
  that runbook asks for at Run. Over a query you typed, the card asks first: **Replace** takes the
  hunt picked, **Cancel** keeps your query. A query the library has, unchanged, is not asked about.
- Every step has a **Description** under its name (a sign-in's under its profile): one line, which
  the runbook's page shows for the step. Left empty, the page describes the step by its kind.
- A sign-in's **Profile** lists the settings file's Microsoft profiles, each with how it signs in
  and its tenant or subscription. A new sign-in is set to the profile that is open, so the
  runbook runs there and nowhere else; pick **Any profile** for one that should run on whichever
  profile is open. A runbook opened keeps what it was saved with, and a profile this computer
  does not have stays, marked "Not in the settings file". When the profile picked is not the one
  open, the card says so: the runbook can be saved, and its sign-in fails until that profile is
  opened from the header. The lists the other steps pick from (roles, workspaces) are always read
  from the profile that is open, so open the runbook's own profile to pick from its own.
- Anything that names something in your tenant or Jira is picked from a list read from the
  profile, never typed: a PIM step's **Role** lists the roles you're eligible for in Entra, PIM
  for Groups and Azure (a group's access or an Azure role keeps its scope, so the runbook
  activates that one); a hunt's or a stale tables check's **Workspace** lists the Log Analytics
  workspaces you can read, after Defender XDR or the profile's own; a Jira record's **Issue**
  lists the 50 most recently updated open issues; a raised issue's **Project** lists Jira's
  projects, **Issue type** that project's types, **Priority** the issue type's priorities after
  **Project default** (which shows the project's own), and **Assignee** the people who can be
  assigned the project's issues (the first 500, apps and closed accounts left out) after
  **Automatic**, **Unassigned** and **Me**; an HTTP request's **API** lists the settings file's
  `apis`, with no list to read. An empty box says what to pick. Each list is
  read when a step first needs it, and **Refresh** reads it again; one that could not be read
  (you were signed out, or Jira had no API token yet) is read again by itself once you sign in.
  A list that is closed never changes at a key: Up, Down, Home, End or a letter opens it, the
  letter moves to the first choice it starts, Enter takes the choice and Esc leaves it as it was.
  On a profile with no Jira site, the Jira steps under **Available steps** say to add one in
  Settings.
- Where there is only one thing to pick, a new step takes it: the one role you're eligible for,
  the one workspace, the one Jira project, the one API. A raised issue starts on **Task** where its project
  has that type and on the project's first type where it does not, and a type the project does
  not have keeps the runbook from being saved until you pick one it has. So does a type whose create
  screen the step can't fill in (a field it requires that a runbook can't set, or a priority it
  doesn't have), with the same words the run would fail with, and an assignee who can't be assigned
  the project's issues. A raised issue's **Summary** shows the runbook's name while it is empty,
  and under it the summary as it will be created today, each input as its placeholder: "Preview:
  Investigate {device}, 2026-12-17". While the runbook asks for something at Run, the placeholders
  a step can use are listed under its comment or description, and one it doesn't have keeps the
  runbook from being saved. A stale tables check's
  **Profile default** shows the workspace it stands for; a profile with no workspace of its own
  does not offer it, and a step left on it there keeps the runbook from being saved until a
  workspace is picked. Its **Stale after** has to be shorter than its **Time range**: a longer
  one written by hand moves to the longest chip that fits when you change either.
- A value in a runbook made on another profile stays until you pick another. It is marked "Not
  eligible on this profile", "Not found on this profile" or the like, under its box and on the
  step's card whether the card is open or not, but only once its list has been read in full: a
  list read in part (one area of PIM could not be read) marks nothing. When the runbook's
  sign-in names another profile than the one open, nothing is marked either, and each list says
  whose it is ("Read from contoso. This runbook runs on fabrikam.").
- A PIM step reads its role's PIM settings once the role is picked, and again after a sign-in.
  **Maximum** then says how long the role allows ("Maximum (4 hours)"), a longer duration can't
  be chosen and its tooltip says why, and one kept from the file that is longer than the role
  allows keeps the runbook from being saved. A role that requires ticket information shows
  **Ticket number** and **Ticket system** (shown too when the step has them), and keeps the
  runbook from being saved without a ticket number. A role that requires approval says so under
  the role, with what a run does at the step: it sends the request and fails until it's
  approved. The reason and ticket are checked as the PIM page checks them (one line, at most 500
  characters for a reason). Settings that couldn't be read are said under the role and stop
  nothing: the step checks them when it runs. A runbook set to another profile is not held to
  the open profile's settings.
- A hunt's query is checked as you type, as on the Hunting page (with Microsoft's parser too, once
  it is turned on in Settings): what the checks find is listed under it, and a mistake that would
  stop it running keeps the runbook from being saved. A warning does not.
- **Save** keeps it, and it joins the rail under My runbooks at once, on every profile opened,
  to run like any other. Saving again changes it; **Delete...** asks first, and its past runs
  are kept. Changes not saved are only let go once you say so: starting a new runbook, opening
  another, copying or importing one, closing the window, or Windows signing out or shutting down
  asks **Save**, **Don't save** or **Cancel**, on this page, wherever you were.
- **Copy a team runbook** copies a team runbook as one of your own, to change as you like: the
  team's stays as it is. The copy keeps which team runbook it came from and a hash of it as it
  was copied (`copied_from` in `my-runbooks.json`, never in the JSON shown or exported), and keeps
  them when saved again. Once the team's changes in anything a run does (anything but its name and
  the descriptions of it and its steps), the copy's page and the builder with it open say "Copied
  from {name}, which has changed since."; **Dismiss** keeps the team runbook's new hash, so it is
  said again only after another change. Once the team runbook is no longer in the settings file,
  they say so until dismissed, and then never again. A copy made before this has no
  `copied_from` and says nothing, and nothing is said while the settings file's runbooks can't be
  read. **Make a copy**, on the menu of one of your own runbooks on the left
  (right-click, Shift+F10 or the menu key) and in the rail, opens a copy of it the same way: named
  "(copy)", not saved, and saved under an id of its own.

- **Inputs**, above the steps, lists what the runbook asks for. **Add input** opens
  the form: choose the kind with a chip, change the name if you like (it starts as the kind's own,
  such as `device`), tick **Optional** if a run may start without it, and **Add**. The
  cross takes it out. Each hunt's query is checked with it declared.
- A **Read incident** step takes its incident from one of the runbook's Incident inputs, picked
  with a chip, never typed. A new one takes the first. In a runbook with none, its card says so and
  its **Add input** opens the form on the Incident type; until there is one, the runbook can't be
  saved.
- Under a hunt opened, **Columns from earlier steps** gives it a column of a step before it that lists rows: choose the
  step, then the column (chips for a check, typed for a hunt, whose columns are its query's), and
  **Add**. The list's name starts as the step's id and the column, such as `alerts_Device`, to
  change if you like; the query is checked with it. The cross takes it out.
- Under a step opened, **Run condition** lists **Always**, **Checks before it** once two steps
  that list rows are before the step, and each step before it but the sign-in: choose one, then
  what it should have ended with (**Has results**, **No results**, **Warning** or **Passed**; the
  first two only for steps that list rows). **Checks before it** asks about every hunt and every
  check that lists rows before the step, as the runbook stands when saved, so one added above it
  later is included. The step's card
  says what it runs only if, such as "Runs only if step 2 (Check alerts) has results" or "Runs only
  if a check before it has a warning". A new **Create Jira issue** step starts on **Checks before
  it** with **Warning**, so a day with nothing to look at raises nothing; a new **Add Jira comment**
  step starts on **Always**, since a clean day is worth recording. Steps a file names together that
  aren't every check before the step keep a choice of their own, such as **Steps 2 and 4**, so
  opening and saving the file doesn't change it. A step moved above one it asks about keeps the
  choice, and the runbook says so until you choose another, or Always.
- **Run step** (the play button on a step's card) runs that step on its own, as the card has it,
  saved or not, after the runbook's sign-in, and shows the result in a panel under the card: its
  status, summary and details, the first 20 rows of its table with how many there were, or why it
  failed and what to do. A step that changes something (Activate PIM role, Add Jira comment,
  Create Jira issue) has **Preview step** (the eye) instead: it makes the step's reads and shows
  what it would send, as [Preview](#previewing-a-run) does, and sends nothing. Which a card has
  goes by what its step does, not its kind; the sign-in and a manual check have neither, and a
  Jira step has neither until its issue or project is set. While the card has an error, the
  button is off and its tooltip gives the error. What the runbook asks for at Run that the step
  uses is asked for in the panel first, checked as the runbook's page checks it, and the panel's
  own button starts it. Steps before it don't run: a list it is given from one is empty, as when that
  step didn't run, and a Jira step adds no check results; the panel says so. One step runs at a
  time: **Cancel** stops it, the cross closes the panel, and taking the step out or opening
  another runbook stops it too. A change to the card while it runs is used the next time. Nothing
  is kept: no run in the runs kept, no report, nothing saved, and the profile can't be switched
  until it has stopped.

You never say what a step waits for: it comes from the order. A step waits for the sign-in or PIM
step before it, so the checks after a role run side by side once it is active, and a Jira record
or raised issue waits for every hunt and every check that lists rows before it (incidents, alerts,
devices, expiry, approvals, stale tables, Defender for Cloud, cases, pivots, device checks, an
incident read, detection rules, Conditional Access and HTTP requests), and adds what each found. A
sign-in is always first, and only once.

A runbook written by hand may wait otherwise: a team runbook copied, one imported or typed as JSON,
or your own file changed by hand. **Save** writes it with what its order gives, as the workflow draws
it. Until it is saved, a line under its name names the steps that changes ("Saving changes what
steps 3 and 4 wait for"), and each of their cards says what it will wait for and what it waited for
("Waits for step 1 once saved, not step 2."). Move the steps so the order gives what they had, or
save it as the order gives it.

**Workflow**, across the top of the page, draws the runbook as its own page will once it is saved:
a box for each step in the column it runs in, the steps that run side by side one above the
other, and an arrow to each step from every step it waits for. It is drawn from what **Save**
would write, so it is always the order the runbook will run in, and it is drawn again as you add,
move or take out a step, or set a run condition. A step with a run condition says what it runs
only if in its box. Choose a box to open that step's card; each box is a button that Tab
reaches. A runbook that can't be saved yet is drawn as far as it can be, and the workflow is put
away while **JSON** is shown.

What keeps a runbook from being saved is said in full under its name, beside **Save**: the step,
the setting and what to do about it.

**JSON** shows the JSON behind the runbook as you build it: the same `runbooks` table a team writes
in the settings file, so **Copy** and paste it there to share a runbook with the team. You can type
or paste into it too: once what is there reads as one runbook, by the settings file's rules, the
steps become what it says, and until then the problem is said under the box and the runbook
cannot be saved. Your text stays as you typed it until you change the steps, when it is written
again from them. The runbook keeps the id the builder gave it, whatever id the JSON has. When
**Save** would write the runbook otherwise than the JSON typed (another id, steps that wait for
other steps than their order gives, a value the builder keeps another way), the panel says so,
and **Show what Save writes** puts that in place of your text.

**Export...**, beside **Copy**, saves the runbook to a JSON file of its own, laid out as
`my-runbooks.json` is, for someone else to open with **Import...**, beside **New runbook** under
your runbooks. A runbook imported opens in the builder as a new one, not
saved: nothing from a file is kept or put on the rail to be run until you have looked it over and
pressed **Save**. A file must hold exactly one runbook, and one over 1 MB is not read. Your own
are kept in `my-runbooks.json`, beside the settings file (`%APPDATA%\ldo-dotnet`, or `settings`
under `LDO_DOTNET_HOME`), which the app writes; it never writes the settings file itself. The file
is read with the settings file's own rules, and one that cannot be read is said so on the page
and never saved over. A runbook of your own with the id of a team runbook is left out. The demo
starts with two of the made-up person's own saved, the Windows 11 daily checks and a Friday
handover, to run, change or delete, and keeps its own runbooks in memory only.

## The rail: pins and folders

The rail has three sections: **Workspace** (the app's pages for the day's work), **Runbooks** and
**Application** (the setup check, diagnostics and settings). It scrolls when it is longer than the window.
Under Runbooks, in order:

- Runbooks **pinned to the top**, the team's or your own, with a pin beside them.
- **Team runbooks**, a group that opens and closes on a click, showing how many it holds while
  closed.
- **My runbooks**, which opens the builder; its chevron opens and closes your own runbooks under
  it: your folders first, each opening and closing on a click, then those in no folder.

Right-click a runbook to **Pin to top** or **Unpin** it, and one of your own to **Edit** it
in the builder, to **Make a copy** of it there, not saved, to **Delete...** it (the builder opens on it and asks first, and its past runs
are kept), or to move it to a folder, to **Move to new folder** (whose name is then ready to type: Enter keeps it, Escape
leaves it), or to take it out of its folder. Right-click a folder to **Rename** it or **Delete folder**;
its runbooks stay, back under My runbooks. Right-click My runbooks or a folder for a **New
folder**, empty, named as it is made.

Your own runbooks can be dragged too: onto a folder, or a runbook in one, to move them into it, and
onto My runbooks to take them out of their folder. The line a runbook would go to is lit as it is
dragged over it; lines it cannot go to stay dark. A folder's name is 1 to 40 characters, and no two
folders share one, whatever the case. Showing a runbook inside a closed group, from the palette or
a link, opens the group so the page on show is always in sight.

The layout is yours: it is kept in `rail.json`, beside the settings file, and every profile's rail
shows the same. A file that cannot be read is an empty layout, and one that cannot be written
lasts until the app closes, with a note to say so. The demo starts with the daily checks pinned
and the Friday handover in a folder called Weekly, kept in memory only.

## The setup check

Every profile has one runbook of the app's own, `Setup check`, beside the Diagnostics page. It
changes nothing: it tries the way out to each Microsoft service, looks at the sign-in, reads your
PIM roles in every area, asks hunting the smallest question there is (`AlertInfo | take 1`, a
table every Defender XDR tenant has), and, when there is an Atlassian profile, checks the Jira
token. For each API in the settings file that takes a password or token, it checks that one is set
in Windows Credential Manager, and sends nothing to the API. Each step that fails says what is missing (a permission, a licence, a token), and the
Diagnostics page shows the requests it sent. Run it first on a new machine or a new tenant, and
whenever something stops working. A runbook in the settings file cannot be called `setup-check`.

### Trying the way out

The first step, as `ldo network test` does, asks Entra ID's sign-in, Microsoft Graph, Azure
Resource Manager and Defender for Endpoint (those the profile's cloud has) for something each
answers without a sign-in, so no token is sent. They go as every other request goes: through the
proxy Windows is set to use, signing in to it as you where it asks, and trusting the certificates
Windows trusts. Its table says, for each, whether it was reached, through which proxy or
directly, and how long it took; Defender's 401 is the answer expected without a token.

A service not reached marks the step for a look, and says what to try:

- the proxy wants a sign-in of its own (407) that your Windows sign-in did not satisfy;
- the proxy cannot be reached, or will not open the way, with the status it answered;
- nothing answers directly, so this network may need a proxy;
- the certificate presented was not trusted, naming who issued it: a proxy that inspects
  encrypted traffic, whose root certificate this computer does not trust yet. The app never
  turns the check off;
- something else answered in the service's place, such as a firewall's page.

The rest of the run goes on either way: a step that then fails says its own reason too.

## Previewing a run

**Preview**, beside the run button, runs the runbook without changing anything. Every read is
made for real: the sign-in, the hunts and checks, and the reads a step that changes something
makes before it sends. Each step that changes something stops there and shows what a run would
send, on its panel:

- `pim`: that it would activate the role and for how long, and the request as it would be sent
  (its start is set when it is sent). A role that requires approval is a warning, as a run stops
  at the step until it's approved. Otherwise what a run would say: the role is already active,
  its activation is in progress, or you hold no such role. A request already waiting for
  approval, or one the role's policy refuses (a ticket it requires, a duration too long), fails
  the step, as it fails a run.
- `jira`: the issue, and the comment as it would be added, built as a run builds it from the
  same results, shown as text.
- `jira-issue`: the project, issue type, summary, priority, assignee and labels, and the
  description as it would be sent; or the issue the `once` rule would leave alone.
- `manual`: nothing is asked, and nobody waits. The check shows "Preview, not asked", the steps
  after it go on as they would after Done, and a Jira record in the preview says its answer is
  given at run time.

Such a step shows "Preview, not sent", with a dashed outline on the diagram. The steps after it
go on as they would after a run that sent it, and [Only if](#only-if) is asked of what the
preview gave: a step that would activate a role counts as succeeded. The summary beside the
button starts "Preview: nothing was sent.", and so do Copy report and Save report..., which end
with what each change would send.

A preview is never kept in the runs kept, never counts as today's run, and offers no **Re-run
failed steps**: after one, **Run** starts from the first step. **Cancel preview** stops it. A
[schedule](#scheduled-runbooks) never previews: when its time comes during a preview of its
runbook, it runs or offers the runbook once the preview ends.

## Stopping a run

**Cancel run**, beside the run button while a run is under way, tells the steps that are running
to stop and starts nothing more. What finished is kept, and so is a change a service had already
taken: a step shows as cancelled only when nothing of it was sent. The steps that were cancelled
say so, and **Re-run failed steps** runs them and whatever had not started. Only Cancel run
does this: a request that times out inside a step fails that step, and the steps that do not need
it carry on. It also ends the wait of a manual check, which Re-run failed steps asks again.

## Scheduled runbooks

Settings has **scheduled runbooks**: a list of schedules, each a runbook, a time of day and the
days of the week it runs on. **Add schedule...** opens a form: pick the runbook from your runbooks
(the team's and your own), type the time (08:00 until you type another) and turn days on or off
(Monday to Friday until you change them). The form says what will happen and when it next runs
before you add it. **Edit...** opens the same form in the schedule's place, and **Remove** takes
it out. The list is in the order of the times.

From its time, on each of its days, while the app is open on this computer, a schedule does its
runbook once:

- A runbook that only reads (hunts, checks of incidents, alerts, devices, expiry, approvals,
  tables, Defender for Cloud, cases, pivots, device checks, detection rules and Conditional
  Access, and reading your PIM roles) runs by itself, and a note in the corner says so.
- A runbook that changes something (a PIM step that activates a role, a Jira record or a raised
  issue), asks for something at Run, or includes a manual check is never run by itself. A note
  offers it and stays until you close it; its Open button shows the runbook's page, and it runs
  when you press Run there. A step that changes something which you have turned off on the page
  does not count.

Opened later than the time, the app does it at once; left open, it does it when the time comes. A
day the app is not open is not made up later, so a schedule for one day of the week waits for the
next week. A day done is kept, so opening the app again that day does nothing more, and neither
does changing a schedule that has run that day. A schedule added or changed after its time today
starts on its next day, so a choice never runs anything there and then.

Schedules due at the same time run one after the other, in the order of their times; a runbook
already running is left to finish and not started again, and a runbook in two schedules due at
once runs once. A schedule follows its runbook by the runbook's id, so renaming a runbook in the
builder keeps its schedules. A schedule whose runbook is gone (deleted, or its id changed in the
settings file) says so in its line and never runs: when its time comes, a note says so and stays
until you close it. Edit it to pick another runbook, or remove it.

Times and days are this computer's own, whatever zone Times shows times in: a shift starts by
the clock on the wall, so a schedule at 08:00 runs at 08:00 local time, summer and winter. The
section names this computer's zone.

It is not a Windows scheduled task: nothing happens while the app is closed. The run's sign-in
step never signs you in by itself, so a sign-in that has run out stops the run where it would stop
a run you started, and says so. The schedules are kept in `schedules.json` in the app's local
folder, on this computer only; the demo keeps them in memory. The single shift start of version
0.4.1 and earlier, kept in `shift-start.json` there, is read as the first schedule, on every day
of the week as it ran then, until the list is first changed or a schedule has run; the app never
writes or deletes that file, so going back to 0.4.1 finds it as it was.

## Notes in the corner

A run that ends while you are on another page leaves a note at the bottom right saying how it
went, and so does each role a PIM request was sent for. A note goes after six seconds, or stays
while the pointer or the keyboard is on it; a note about a failure stays until you close it. At
most three show. Each says what the page it came from also says, so closing one loses nothing.

A note about a page has an **Open** button that shows it: the run that ended, the runbook a
schedule ran or offers, the runbook just saved in the builder, or PIM for a role about to end. A note
about something that can be undone, a step taken out in the builder, has an **Undo** button too,
which is off once it can no longer be undone.

## The runs kept

Each run of a runbook is kept on this computer, the last 30 of them, in
`%LOCALAPPDATA%\ldo-dotnet\runs\<id>.json` (or `local\runs` under `LDO_DOTNET_HOME`, and
[elsewhere](profiles.md#where-the-files-are) for the Store's app). The
runbook's page lists them beside the chosen step: when each started, in your own time, how many
steps succeeded, how long it took, whether it ran again only what was left over, and the first
step that failed and why. Before a run, the line by the button says whether the checks have run
today.

A dot beside each runbook in the list of pages says how today's checks went, from the last
run kept today: green when every step finished, red when a step failed, amber when it was
stopped or a check found something to look at, violet while a run is under way, and no dot when
the checks have not run today.

A run keeps each step's summary and, for a step that failed, the problem's text: never a token
and never a raw error message. A file that cannot be read counts as no runs, and a run that
cannot be kept is still shown, with a line saying it was not kept. The demo keeps its runs in
memory only.
