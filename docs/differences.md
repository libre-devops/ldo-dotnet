# Where the app differs from ldo and ldo-go

The app does what the `ldo` command line tool and its Go port do, read from the same specs. In
a few places it deliberately does something else. Each one is listed here with its reason, so a
person who knows the other tools is not surprised.

## Requests

- **Requests are paced to each service's published limits**, so a runbook that runs many checks
  side by side does not find them by being refused. The other tools send as fast as they are
  asked, and wait only once refused. For each service, at most four requests are out at once,
  and:
  - Microsoft Graph's advanced hunting: 45 a minute and 1,500 an hour (Microsoft says at least
    45, more in a large tenant, so 45 is safe in any). Hunting queries are counted apart from
    Graph's other requests, four at once of their own, so slow queries never hold back the reads
    of roles, users or incidents, and a busy hunting service holds back hunts alone;
  - Graph's security alerts and incidents: 150 a minute between them;
  - Graph's Identity Protection and Conditional Access: one a second;
  - Defender for Endpoint: 100 a minute and 1,500 an hour for each of its operations.
- **A service that says it is busy holds back every request to it.** When one request is answered
  429 (too many requests) or 503 (busy), every request to that service waits as long as it asked
  (or one to thirty seconds, doubling, when it does not say), not only the one refused. Microsoft
  says a 429 can come before a published limit is reached, so this matters as much as the pacing.

The Diagnostics page says how long a request waited for its turn, when it waited half a second
or more.

## PIM

- **A deactivation answered `Revoked` or `PendingRevocation` worked.** The other tools call it a
  failure. Microsoft's only worked example of a removal is answered `Revoked`, so the app counts
  it as changed for a deactivation. For an activation it is still a failure.
- **A request's start time is stamped when it is sent**, not when it is planned. A plan holds
  what was decided, and the body is built from it at the moment it goes, so a plan confirmed a
  minute after it was made does not ask PIM for a start in the past.
- **A role is found by its ids**, never by its name: Entra by role definition and directory
  scope, a group by its id and access, Azure by role definition and scope. Nothing is typed, so
  the other tools' rules for names that match two roles are not needed.
- **An Azure role's settings are found by matching the role definition** on the policy
  assignments Microsoft returns, rather than trusting a filter Microsoft does not document and
  taking the first answer.
- **A request listed as `PendingAdminDecision` counts as waiting**, like `PendingApproval`, so a
  second activation does not ask twice.
- **When a refusal names a rule that failed** (MFA, an authentication context, a ticket and so
  on), the hint for that rule is shown even on a Graph 403, where the other tools show the
  general hint about Graph's PIM permissions.
- **Any error while sending fails that row and keeps the results so far.** The other tools lose
  the table when the error is not one from the service.
- **Requests waiting on you can be approved or denied.** The other tools only activate and
  deactivate your own roles. Deciding uses Graph beta and an Azure preview API, the only ones
  Microsoft has for it.
- **The requests waiting on you are a runbook step too.** The `approvals` step lists them, for a
  check at the start of a shift; it decides none.

## Profiles

- **The app keeps its profiles in its own JSON file**, `%APPDATA%\ldo-dotnet\settings.json`,
  not in the CLI's `config.toml`. It is laid out as the CLI's config (`[microsoft.profiles.prod]`
  is `"microsoft": {"profiles": {"prod": {...}}}`) with the CLI's keys, so a profile can be
  copied across by hand; the CLI's keys for what the app does not do yet (`workspace`, `workspace_id`,
  `mde_url`, `token_cache`) are let be, and any other key is refused, apart from the app's own
  `vaults` (see [Expiry](#expiry)). Reading TOML would need a
  parser the app does not otherwise depend on, and a file of its own means the app can never
  break the CLI's.
- **Only two sign-in methods**: `azure-cli` and `interactive`. A profile set to one of the
  CLI's others (`device-code`, `client-secret`, `workload-identity`, `managed-identity`) is
  refused with a line saying so, rather than opened and failing at its first call.
- **The app runs the Azure CLI's sign-in for you.** The CLI tells you to run `az login` and stops.
  The app's Sign in button runs `az login --tenant` for the profile's tenant (with
  `--allow-no-subscriptions`), in the browser, for at most five minutes, and ends the `az` it
  started when you cancel. It never shows what `az` prints: only Entra's error code. A person at
  a window has no terminal beside it to be sent to.

## Jira

- **The API token is kept in Windows Credential Manager**, given once on the Jira page, rather
  than read from `JIRA_TOKEN` (or a profile's `token_env`) each run. A desktop app has no shell
  to export a variable in, and Credential Manager is protected by the person's own sign-in. The
  CLI's `token_env` key is let be.
- **A token the site refuses is forgotten**, so a wrong or revoked token is never sent again;
  the CLI sends whatever its variable holds.
- **There is no profile from the environment** (`JIRA_INSTANCE` and `JIRA_EMAIL`): the app reads
  only its settings file.
- **The runbook's record is a comment written for it**, a line for each check and its rows, rather
  than text a person passes to `ldo jira comment`. Unlike the CLI, which leaves alone a comment
  that says the same already, a runbook adds its comment every time it runs, since each run is an
  event of its own; it reads the issue's comments first only so that Re-run failed steps never adds
  one twice when Jira gave no clear answer to the first try.
- **A runbook can raise an issue** (`jira-issue`), which the CLI has no command for. It reads the
  project's kinds of issue and the issues it raised there first, and leaves alone one with the same
  summary (the runbook, what it was given at Run, the day), so a run again the same day raises
  nothing; the issue is sent once, never again on a timeout.
- **A search reads the first 50, 200 or 1000 issues**, chosen on a chip, rather than any number
  given to `--limit`; it says when there are more than it read. A project chosen from the list
  replaces the query with that project's issues not done, where `ldo jira issues` refuses a query
  and `--project` together.
- **A search reads on while Jira gives a page token.** Atlassian's description of the search
  makes the token the sign of a further page, and `isLast` an extra that need not be there. The
  CLI stops at a page that does not say `isLast`, which can cut a list short. To keep a search
  from going round for ever, a page that says there is more but gives no issues, or gives a token
  already followed, ends it, and the page says there are more than it read.
- **A query holding a control character is refused** before it is sent: a query is one line of
  text, and a pasted one with a line break in it is almost always a mistake.
- **One form instead of `assign`, `transition`, `label` and `comment`.** Any of them can be asked
  at once, of the issue shown or several ticked, and the plan is reviewed first, as the CLI's run
  without `--write` is. An issue that cannot be changed as asked (nobody found, no transition to
  the status) is marked on its line and can be left out, where the CLI stops the whole run.
- **Each change to an issue counts as one of the 20.** The CLI counts issues towards
  `--max-changes`; the app counts requests, so an issue given to someone and moved is two of its
  20. Each request gets its own permit and is sent once.
- **An assignee or labels are not sent again after a timeout either.** The CLI sends those two
  again, as doing them twice does them once; the app keeps the rule every write follows here, and
  sends nothing again unless Jira said it did not take it.

## Runbooks

- **Runbooks of your own are the app's alone.** The My runbooks page builds them from the
  app's steps and keeps them in `my-runbooks.json`; the CLI has nothing like it.

- **Defender for Cloud is a runbook step, not three commands.** The `defender-for-cloud` step
  reads what `ldo azure secure-score --controls`, `recommendations` and `defender-plans` read, in
  one go, for a morning's checks; the app has no page of its own for it, since Defender for
  Cloud's portal is that page. It counts from a `severity` (High when not given) where the
  command lists every failing recommendation, takes the profile's subscription or every one the
  sign-in sees (no `--subscription`), and lists at most 500 failing in its table.

- **A runbook can read a team's own API.** An `http` step sends one GET to an API the settings
  file names under `apis`, such as a CMDB, signed in to with Basic or a bearer token kept in
  Windows Credential Manager, and lists what it returns as a table. The CLI has no `apis` table and
  no such command, and a script around it would call `curl` itself; the app sends only GET, only
  over https to the API's base URL, follows no redirect, and puts only the runbook's inputs in the
  request. See [HTTP requests](runbooks.md#http-requests).

- **The network test is a step of the Setup check, not a command.** It tries what `ldo network
  test` tries, without `--url`, ServiceNow or a `--timeout` (each service has ten seconds). The
  proxy and the certificates are Windows' own, as every request of the app's uses, so there are
  no `proxy` or `ca_bundle` settings to show, and a proxy that wants a sign-in gets your Windows
  sign-in first.

- **Runbooks are the app's own.** The CLI has no `runbooks` table: the app's settings file is laid
  out as the CLI's config, but it is a file of the app's own, so the table never reaches the CLI.
  See [Runbooks](runbooks.md).

- **A runbook can ask for something at Run.** `inputs` asks for a device, a user, an IP address, an
  incident, a file hash or a line of text before each run, checked as its kind says, and gives it to
  every hunt as a KQL string by name (`let device = "...";`), where a script around the CLI would
  take an argument and paste it into the query. A note of several lines goes only in Jira text and
  the run report, never to a hunt.

- **A hunt can be given what an earlier step found.** `use` puts a column of an earlier step's table
  before a hunt's query as a KQL list (`let name = dynamic([...]);`), each value escaped, where a
  script around the CLI would paste values into the query itself.

- **A step can run only if an earlier one found something.** `only_if` chains a runbook's steps
  (hunt deeper only if the alerts check found some), which a shell script around the CLI would do
  with its own `if`. A step not needed sends nothing and lets the rest run.
- **Scheduled runbooks run while the app is open** (Settings): each schedule is a runbook, a time
  of day and days of the week. One that only reads runs by itself once on each of its days from its
  time, and one that changes something is only offered in a note. The CLI is run by something
  else, such as cron, and has nothing like it.

## Cases

- **Cases are the app's own.** The CLI has no cases command yet. The page reads Graph's beta case
  management, and only reads. The line above its title, `$ ldo xdr cases`, is the name the command
  is to have, as every other page shows the command it stands beside.
- **Cases are a runbook step too.** The `cases` step reads what the Cases page reads and lists the
  open cases overdue or due within a day, those with no owner, or every open one, for a check at
  the start of a shift.

## Devices

- **The operating system's version is called that.** Defender's `version` field is the
  operating system's version (24H2, 22.04); `ldo xdr machines` shows it as the agent version. The
  app shows it beside the platform, as Windows 11 24H2.
- **`devices show` is a device's details.** Choosing a device reads it in Entra and Intune
  beside Defender, with the same notes on what looks wrong. Entra is not required: a name not in
  Entra still shows the rest, where the CLI starts from Entra. The groups are read without
  Graph's advanced queries (the list of what a device is in, keeping the groups), with the same
  result.
- **`av-signature` is two checks on the Device checks page.** "Antivirus up to date" and
  "Signature at least" a version (`--at-least`), from the same Advanced Hunting query, through
  Graph only (`--endpoint` is not offered). A cell shows the signature version and whether it is
  current; the engine, platform and mode are not shown, and the query is not shown
  (`--show-query`).
- **`devices check` and `watch` are the Device checks page.** The checks are the CLI's, with the
  same words for what was found. The list comes from the page (pasted), not a file or a sheet;
  eight devices are looked up at once (`--workers` is not offered); and a watch waits 2, 5 or 15
  minutes between passes and runs until every device is right or it is stopped, where the CLI
  takes `--interval`, `--timeout` and `--max-passes`. A watch always checks only the devices not
  yet right (the CLI's `--recheck` is not offered). A group's devices are read without Graph's
  advanced queries (all its members, keeping the devices), with the same result.
- **A device's alerts and vulnerabilities are in its details.** `alerts --device` and `vulns` are
  read when a device is chosen. Its alerts are every open one, of any age, with resolved ones
  counted, where the CLI reads the last seven days (`--since`) and lists resolved ones only with
  `--include-resolved`; its vulnerabilities list the 25 most severe, where the CLI lists them all.
  `ldo xdr alerts` across the tenant, and `indicators`, are not in the app yet.
- **One page for `machines` and `stale`.** Names are looked up as the CLI does; the stale list's
  days are chips (7, 30 or 90) where the CLI takes any number.
- **Defender's long-standing address.** The app reads `api.securitycenter.microsoft.com`, as the
  CLI does, in the public cloud, and `api-gov.securitycenter.microsoft.us` in US Government; it
  does not pick a regional address.
- **Device checks are a runbook step too.** The `device-checks` step makes the checks of `devices
  check` that take no value (in Entra, onboarded, active, in Intune, compliant, antivirus up to
  date) on devices the runbook names, is given at Run or an earlier step found. It reads each
  service on its own, so one that refuses the sign-in leaves the other checks standing, where the
  page and the CLI stop at a refusal. Its table has a row for each check a device failed, rather
  than a column for each check.

## Alerts

- **`xdr alerts` is the Alerts page.** The window is the last day, week or month, where the CLI
  takes any `--since`; up to 1,000 are read, where the CLI takes `--limit` (200 by default). The
  severity is any, medium and up, or high (`--severity` takes low too), and resolved ones are a
  choice on the page (`--include-resolved`). `--device` is the Devices page: choose the device to
  see its alerts. The page also narrows what was read by words typed, which the CLI does not.
- **Alerts are a runbook step too.** The `alerts` step reads what the Alerts page reads, over 1 hour,
  24 hours, 7 days or 30 days, from a least severity (low included), and those not resolved unless
  its `status` is `any`, for a check at the start of a shift that can expect none. It chooses by
  severity and status before it keeps the newest 1,000, and a read that may have left some out
  says so in its summary and never counts as finding none. With `source` `all` it reads every
  Defender XDR service's alerts through Microsoft Graph instead, which the Alerts page does not.

## Indicators

- **`xdr indicators` is the Indicators page.** It reads the same list and shows the same columns,
  and adds a type chip, a filter, the expiry flagged within a week, and an indicator's device
  groups, description and recommended actions when it is chosen. It sorts newest first, where the
  CLI keeps Defender's order unless `--sort` is given.

## Users

- **`entra user-groups`, `user-roles` and `sign-ins` are one page.** A person is looked up once and
  all three are read side by side. The CLI reads either direct or nested groups; the page reads
  both and says which each is. A display name two people share is refused, where the CLI lists
  both.

## Conditional Access

- **`entra ca-policies` is the Conditional Access page.** It reads the same policies and adds a
  state chip, a filter, the policies changed in the last week marked (on the rail too), and a
  policy chosen in full with its ids named (users, groups, roles, apps and named locations). The
  CLI shows only counts of ids.

## Expiry

- **`entra app-credentials` and `keyvault expiry` are one page, Expiry.** Both read the same
  things as the CLI and are shown together, soonest to end first, with a window chip (7, 30 or 90
  days, or all) where the CLI takes `--expiring`, `--within` and `--all`. Expired credentials are
  always shown, where the CLI can hide them; vault items turned off are shown under All alone,
  where the CLI takes `--include-disabled`. Every kind is read, where the CLI takes `--kind`.
- **A profile can name its vaults** with `vaults`, which the page starts with. The CLI has no such
  key and takes the vaults on the command line or from a file.
- **A run of the page never exits 3**: the rail's mark is how it says something has ended or is
  ending.
- **Expiry is a runbook step too.** The `expiry` step reads what the page reads, the vaults the
  profile names alone, and lists what has ended or ends within its `within` (`30d` when not
  given), for a check at the start of a shift.

## Timeline

- **`xdr timeline` is the Timeline page.** It sends the CLI's query, with the names in capitals,
  which Advanced Hunting matches either way. The window is the last hour, day, week or month,
  where the CLI takes `--today`, `--yesterday`, `--since`, `--from` and `--to`; the newest 1,000
  are read, where the CLI takes `--limit`. It asks Graph's hunting API only: `--endpoint`
  (Defender for Endpoint's own, which has no alert tables) is not here. The kinds are chips, and
  after a read they and a filter narrow what is shown without reading again; each kind's count, a
  chosen event's details, and the Devices page's **Open timeline** button are the app's own.

## Client analyzer

- **`xdr analyzer` is the Client analyzer page.** It reads the same files the same way, from a
  port of the CLI's reader tested on the CLI's own cases. `--severity` is the severity chips,
  `--facts` the Facts view, and `--guidance` is each finding's details. Results are opened with
  Windows' dialog or dropped on the page; the page keeps them open until cleared, and choosing a
  device narrows the rows to it.

## Hunting

- **Checking a query before it is sent is the app's own,** with its checks of the shape or, once
  turned on in Settings, Microsoft's KQL parser (Kusto.Language, built from its Apache 2.0
  source).
- **A query is given four minutes to answer, and is not sent again when they pass.** The other
  tools give a hunting query the 30 seconds every request has and send it again each time they
  pass, so a query Defender needs longer for is run four times and never answers. Defender gives
  up on a query at three minutes itself, so the app waits a little over that. When even that
  passes the query may still be running, and sending it again would spend the tenant's hunting
  allowance twice, so it fails once, saying to narrow it. A query whose connection failed, or
  that found the service busy, is still sent again. A query in a Log Analytics workspace follows
  the same rule, where `ldo logs query` sends it again.

## Pivot

- **`xdr pivot` is the Pivot page.** It sends the CLI's query, from the same copy of the tables
  file. The window is the last day, week or month, where the CLI takes `--today`, `--yesterday`,
  `--since`, `--from` and `--to`. It searches every table with a column for the kind: `--table` is
  not here yet. It asks Graph's hunting API only, so `--endpoint` is not here. Indicators are
  pasted, not read from a file (`--from-file`, `--column`, `--sheet`, `--where`). A hunt of each
  sighting's events, to copy or open on the Hunting page, is the app's own.
- **A pivot is a runbook step too.** The `pivot` step sends the Pivot page's query for what the
  runbook is given at Run and the values of earlier steps' columns, over 1 hour, 24 hours, 7 days or
  30 days. A value from an earlier step that is not of the kind is left out and counted, where the
  page refuses the list.

## Detections

- **`xdr detections list`, `show` and `export` are the Detections page.** It reads the same
  rules through Graph's beta and writes the same YAML, from a port of the CLI's conversion tested
  on files the CLI wrote. `--status` is the status chips and `--name` the filter; `show` is
  choosing a rule, and `--yaml` its YAML, to copy or save. `export` writes the rules shown, into
  a folder chosen in Windows' dialog: `--no-id` is unticking **Keep ids**, and `--force` is
  ticking **Overwrite existing files**. Opening a rule's query on the Hunting page is the app's own.
- **`check` and `test` are not here yet.**

## Incidents

- **One page instead of `top`, `latest`, `list` and `summary`.** The page reads a window (open
  incidents, or all of them) and sorts it most severe first; the severity chips give the
  summary's counts, and the filter and chips narrow it without reading again.
- **One form instead of `assign`, `status`, `classify`, `close`, `comment` and `tag`.** Any of
  them can be asked at once, of one incident or several ticked, and the plan is reviewed first,
  as the CLI's dry run is.
- **A comment counts as a change of its own.** The CLI counts incidents towards
  `--max-changes`; the app counts requests, so an incident whose fields change and that gets a
  comment is two of its 20. Each request gets its own permit, sent once, and a refused field
  change leaves its comment unsent.
- **No 2,000-incident cap.** `ldo` stops at 2,000 and says the list was cut short. The app's
  windows stop at 30 days, so it reads the whole window, up to the page limit every list has.
