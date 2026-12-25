# Changelog

## 1.0.5

- Saving or removing a Jira token, or an API's password or token, is read back a moment later
  and made again if Windows Credential Manager didn't keep it, up to five times. Credential
  Manager can lose a change made at the same moment as another program's, so a token could be
  gone after saving, or still there after removing it. The app takes its turn with ldo, ldo-go
  and LibreDevOpsHelpers, which change Credential Manager the same way.
- The README says the zip on Releases isn't code-signed; the Microsoft Store's copy is.

## 1.0.4

- The Settings page lists the settings file's profiles, and **Add a profile** adds another
  beside them, such as a browser sign-in beside an Azure CLI one, without editing the file by
  hand. It adds the profile after the last one, leaves the rest of the file as it is, checks it
  as the app reads it, and reloads the settings.
- A step or page that can't run with Azure CLI sign-in says where to add a browser sign-in.
- The taskbar, Start and desktop icons are drawn for each size Windows shows them at, and the
  taskbar no longer puts the icon on a square of the accent colour.
- [Profiles](docs/profiles.md#adding-a-browser-sign-in-later) says how to add a browser sign-in
  to an Azure CLI setup, and why `az login --scope` doesn't help.

## 1.0.3

- The Settings page has **Open the demo**, as the welcome page has, so the app from the Microsoft
  Store can open the demo once it opens on your own tenant.
- A release's Store step logs Partner Center's own error when it fails, with the package's
  upload address hidden.

## 1.0.2

The first version the release sends to the Microsoft Store itself.

- The Detections page's YAML for Terraform, and its export, write a rule's look-back, its
  event grouping (one alert for all of a run's events), the Sentinel workspace it reads, and its
  incident settings (kept out of correlation, alert grouping), as `ldo xdr detections export`
  0.21.1 does. Each is written only where it is not Defender's default, and
  terraform-msgraph-xdr-custom-detection-rules 4.3.0 sets back what a file leaves out, so a rule
  exported before lost them when applied.
- The README links the app's Microsoft Store page.

## 1.0.1

The first version in the Microsoft Store: Partner Center refused 1.0.0's package, made before
the developer account's publisher name changed.

- The Store package's publisher is Libre DevOps, the developer account's name in Partner Center.
- The README, the licence notices, the contributing, security and privacy pages and the issue
  forms name the app as My SOC Shift (ldo-dotnet), so it is clear they are the same app.
- A release sends its package to the Microsoft Store once approved, signed in to Partner Center as
  the app registration `deploy/store-publisher` makes. A pre-release is not sent.

## 1.0.0

The first release for the Microsoft Store, as My SOC Shift.

- The repository is now `libre-devops/my-soc-shift` (GitHub forwards the old address), and a
  release's zip is `my-soc-shift-<version>-win-x64.zip`. The program inside is still
  `LibreDevOps.Ldo.Desktop.exe`.
- PRIVACY.md says what the app keeps on the computer and what it sends: nothing comes to us.
- The app is called My SOC Shift: the name it is reserved under in the Microsoft Store, on its
  title bar, in its Start menu entry from the Store, and beside the version in the status bar and
  on the Settings page. The repository, the program and its folders keep the name ldo-dotnet.
- The app from the Microsoft Store keeps its settings, runbooks, sign-ins, runs and crash reports
  in its package's own folder, and shows that path, rather than splitting them between AppData and
  the private copy Windows gives an app from a package.
- The docs say how to remove the app registration and the demos once a test is over, and that
  the app sends traces and measurements over OTLP, not logs.
- `deploy/expiry-demo` makes an open Key Vault with a secret that ends in 14 days, for the Expiry
  page on a test tenant.
- The KQL check knows Defender's DisruptionAndResponseEvents table as Microsoft's reference now
  lists it (read again on 22 December 2026): DataSource in place of DataSources, and AlertId,
  ActionReason, FailureReason, AccountObjectId, ApplicationId, ApplicationObjectId and
  ServicePrincipalObjectId.
- PIM: an activation's duration is chosen on a slider, from half an hour up to the longest the
  role's settings allow, rather than typed; the ticket's fields show only when a role's settings
  want a ticket.
- A page's warning now wraps, so the whole of it shows: on 14 pages a long one ran off the edge,
  cut off before the hint saying what to do (such as a browser sign-in for incidents).
- The app registration's Terraform asks for Graph's `SecurityAlert.Read.All`, which a runbook's
  `alerts` step reading every service's alerts needs; Profiles lists it too.
- `deploy/conditional-access-demo` makes a Conditional Access policy for a test tenant, and
  `deploy/pim-demo` some PIM eligibilities; `deploy/README.md` says what each page needs in a
  test tenant and where it comes from.
- Profiles: the app registration a browser sign-in needs can be made with Terraform, from
  `deploy/app-registration`: a public client with no secret and every read permission the app
  uses, with admin consent, and the write ones too when asked for. See Profiles.
- PIM: reading your Azure roles no longer fails on a real tenant. Your own requests are now asked
  for as the requests made for you, which Azure answers at the root for everyone; asking for the
  requests you made was refused there (InsufficientPermissions), even for a Global Administrator,
  so the PIM page and the setup check's PIM step failed.

## 0.7.0

- Runbooks: an HTTP request step (`http`) sends one GET to an API your team names in the settings
  file under `apis`, such as a CMDB, with the runbook's inputs and the day in its path and query,
  and lists the rows it returns as a table that a Jira record includes and a later hunt can be
  given. It goes only over https to the API's base URL, follows no redirect, and changes nothing.
  Its password or token is set in Settings, under APIs, and kept in Windows Credential Manager,
  never in the settings file, and one the API refuses isn't sent a second time.

## 0.6.0

- Runbooks: a Note input, several lines of up to 4,000 characters asked for at Run, such as a
  handover. It goes only in a Jira comment, a new issue's description and the run report, as plain
  text, never into a hunt or an issue's summary: a runbook file that puts it there is refused,
  saying where. The run page's box for it grows with its lines, and the builder offers it.
- Runbooks: the alerts check can read every Defender XDR service's alerts (Office 365, Identity,
  Cloud Apps, Entra ID Protection and the rest) through Microsoft Graph, with a Source column, as
  well as Defender for Endpoint's alone. The builder's card has chips for it (`source: all` in the
  file); a runbook written before reads Defender for Endpoint's, as it did. Every service's alerts
  need SecurityAlert.Read.All, so an Azure CLI profile says the step can't run.
- Runbooks: a team runbook you copy is remembered, and once the team changes it, the copy's page
  and the builder with it open say so, with Dismiss. A team runbook removed from the settings file
  is said once the same way. Copies made before say nothing.
- Runbooks: a Check cases step (`cases`) lists Defender XDR's open cases that are overdue or due
  within a day, by due date or SLA, or those with no owner, or all of them, the most urgent first,
  and warns when it lists any. A case Defender made for an incident opens the incident in Defender.
  It changes nothing.
- Runbooks: a Pivot on indicators step (`pivot`) looks for IP addresses, file hashes or users in
  every Defender XDR table, as the Pivot page does, from an input given at Run or the columns of
  steps before it, and lists each sighting, with a warning when there is any. Each value is checked
  as the Pivot page checks it before it goes into the query. It changes nothing.
- Runbooks: a Check devices step (`device-checks`) checks devices named in the runbook, given at
  Run or found by steps before it, as the Device checks page does (in Entra ID, onboarded, active,
  in Intune, compliant, antivirus up to date), lists each check a device failed, and warns when any
  failed. A service that refuses the sign-in leaves the other checks standing. It changes nothing.
- Runbooks: a Read incident step reads the incident whose number is given at Run, with a row for
  each alert, its devices and users, and the incident's status, owner, classification and
  determination. A hunt after it can be given the devices or users. The incident's page and each
  alert's open in the Defender portal. An incident not resolved is a warning. In the builder, the
  step picks one of the runbook's Incident inputs, and its card offers Add input when there is none
  (`incident` in the file).
- Runbooks: a Check detection rules step lists the custom detection rules that are auto-disabled,
  disabled or both, and any it finds is a warning (`detections` in the file, with `status`). Open
  Detections opens the Detections page.
- Runbooks: a Check Conditional Access step lists the policies created or modified in the last
  hour, day, week or 30 days, in any state or in one (`conditional-access` in the file, with
  `window` and `state`). Any it finds is a warning, and Open Conditional Access opens the page.
- Runbooks: Run step, on a builder card whose step only reads, runs that step on its own, saved or
  not, after the runbook's sign-in, and shows the result in a panel under the card: its summary
  and details, the first 20 rows with how many there were, or why it failed. A step that changes
  something has Preview step instead, which sends nothing. What the step uses of the runbook's
  inputs is asked for first; the steps before it don't run, and nothing is kept.
- Workspace pages read at a larger text size (125%, 150%, 200%): a page scrolls when the window
  is too short for it, keeping a few rows of its table in sight, and a row of buttons, chips or
  boxes goes onto another line rather than run off the page or over other words. A table keeps
  the room for the column that says what a row is: the details of the row chosen go under the
  table where beside it the table would be too narrow, and a table scrolls sideways where the page
  is narrower than it needs. The forms over a page (activating a role, managing incidents, editing
  Jira issues, approving or denying a request, adding hunt results to a Jira issue) grow with the
  text, and their boxes go one under another rather than shrink. The status bar's request count
  goes under the status where both don't fit. At 100%, Cases' Last modified and Approvals'
  Duration and Requested columns are no longer cut short, and Hunting's toolbar no longer runs
  into itself in a narrow window.

## 0.5.0

- Runbooks: Preview, beside Run, runs every read of a runbook and shows what each change would
  send without sending it: the PIM request, the Jira comment, or the Jira issue with its fields and
  description. A preview is never kept in the run history, never counts as a scheduled runbook's run
  and offers no Re-run failed steps, and its report says at the top that it was a preview.
- Runbooks: a Manual check step for a check made by hand, such as reading the phishing mailbox.
  It shows its instructions and an optional link, and waits for Done, Found something (with a
  note) or Skip while the other steps run. Its answer goes in the run report and the Jira record,
  run conditions and Checks before it count it, and a runbook with one is offered by its schedule,
  never run by itself. Steps now start as soon as the steps they wait for end, so a long step holds
  up only the steps after it.
- Runbooks: an incidents check's table has Devices, Users and Updated columns, and a hunt after it
  can be given the devices or users, each one a value of its own. The check can read anyone's
  incidents, unassigned ones or the signed-in user's, open ones at any time, by when they were
  created or last updated, and from the service sources chosen; the builder's card has chips for
  each (`owner`, `window: any`, `by` and `sources` in the file). A runbook written before reads as
  it did.
- Settings: shift start is now scheduled runbooks, a list of schedules, each a runbook, a time and
  the days of the week it runs on (Monday to Friday for a new one). Add schedule... asks for the
  three and says what will happen; Edit... changes a schedule in its place and Remove takes it
  out. Schedules due together run one after the other. A schedule keeps its runbook when you rename
  the runbook in the builder, and one whose runbook was deleted says so and never runs. The shift
  start you had is the first schedule, on every day as before; it's kept in `schedules.json`, and
  `shift-start.json` is left as it was.

## 0.4.1

- Runbooks: a step's name, kind and state are shown whole at the top of its panel at any text
  size, and its buttons go to a second line when there isn't room beside them. The name used to
  be cut short, at 100% too when the step had several buttons.
- Runbooks: when the run page is narrow for the text size, the run history goes under the step's
  panel, which then takes the page's width, and the run's summary goes on a line of its own under
  the Run button rather than into a narrow column. Copy report and Save report... stay beside Run.
- Runbooks: the labels of a step's details take only the width they need, so a value has more
  room and wraps at spaces and hyphens.

## 0.4.0

- Runbooks: the check results an Add Jira comment or a Create Jira issue step sends have a
  heading with the runbook's name and the day, each check's name in bold, and the rows a check
  found as a table with a header row, in place of a line a row. Empty values are empty cells, and
  a value is only ever text: a link or markup in it is sent as written.
- Runbooks: a Jira record, a raised issue's summary and `{date}` are dated today in the time zone
  chosen in Settings (Times). They used the UTC day: east of UTC a morning's run was dated the day
  before, and west of it an evening's the day after, so a Create Jira issue step could raise two
  issues in one working day.
- Hunting: Add Jira comment... dates the comment today in the time zone chosen in Settings
  (Times), as a runbook's Jira record is. It used the UTC day.
- Runbooks: when Jira creates a Create Jira issue step's issue but its key can't be read from the
  answer, the step ends with a warning to find the issue before running the step again. It used
  to fail as refused, though the issue was there.
- Cases: Open in Defender opens a case's incident only when Graph gives its address on the
  Defender portal, as a runbook's incident rows do. It used to open any https address.
- Runbooks: a runbook of one step says "1 step succeeded" in its summary and run history, not
  "All 1 steps succeeded", and "0 of 1 step succeeded" when it fails.

## 0.3.0

- Runbooks: a step's table is the Hunting page's results table: columns as wide as their values,
  sideways scrolling, sort by a column, Find in results, Copy value on a right-click, and Save as
  CSV... beside Copy table, which now sits above the table. Find, sort, copy and save take every
  row, not only the first 50 drawn. The table can be reached and read with the keyboard and a
  screen reader.
- Runbooks: an incidents check's rows open the incident in the Defender portal: select a row, then
  Open in Defender, Enter, or a right-click, which also offers Copy link. Only the address Graph
  gives on the portal of the profile's cloud is opened; alerts, devices and Defender for Cloud rows
  have no link.
- Runbooks: a Jira step's issue is an Open SOC-1052 button that opens it in the browser, with Copy
  link on a right-click. A step's values can be selected and copied, and a long label wraps
  rather than being cut off.
- Hunting: the cells of the results table can be reached with Tab and the arrow keys.
- Runbooks: Add Jira comment adds its comment every time the runbook runs. It used to add none
  when the issue had the same comment already, as a second run on the same day with the same
  findings did. Re-run failed steps still never adds a comment twice: when Jira may have taken
  the first try, the issue is read first. A comment Jira took but whose answer couldn't be read
  no longer fails the step.
- Runbooks: one check that fails no longer loses the Jira record. An Add Jira comment or Create
  Jira issue step with the check results runs once any check it records succeeded, with a line
  for each check saying what became of it (failed, with the reason; cancelled; skipped; disabled;
  condition not met; or partial results), and ends with a warning that says how many checks
  didn't succeed. Re-run failed steps makes the comment again with the check that now succeeds.
  A step without the check results waits for every check, as before, and its summary no longer
  ends "Checks: 0. Findings: 0.". Until now one failed hunt skipped the record.
- Runbooks: a run condition can ask about several steps (`steps`), or about every step the step
  waits for (no `step`), such as a Jira issue raised only if any check before it has a warning.
  "No results" and "Passed" over several steps are met only when each of them answered in full.
  The builder's Run condition offers **Checks before it** once two hunts or checks are before a
  step, and a new Create Jira issue step starts on it with Warning, so a clean day raises nothing.
  The demo's Device investigation raises its issue when any of its three hunts found something.
- Runbooks on a profile that signs in with the Azure CLI say before a run which steps it can't
  run (a hunt in Defender XDR, incidents, PIM for Entra roles and groups, the PIM roles read) and
  what to do: a line above Run names them, their boxes in the diagram are marked, and each step's
  panel says why. The approvals check says it reads Azure role requests only. In My runbooks the
  step's card, its box in the workflow and the steps to add say the same, judged by the profile
  the runbook's Sign in step names. Nothing is stopped, and Save never is.
- A runbook's Sign in step asks for a token for each service its steps use (Microsoft Graph,
  Azure Resource Manager, Defender for Endpoint, Log Analytics, Key Vault), leaving out steps
  disabled on this device. A service the Azure CLI needs you to sign in to on its own
  (`az login --scope`) is found as the run starts, named in the step's failure, and signed in to
  with Sign in in the header, which stays offered until each such service is. It used to check
  Azure Resource Manager only, and the step that used the service failed halfway through the run.
  The step's request panel says how the profile signs in and which services it checks.
- A refused read or change gives the hint for how its profile signs in: with browser sign-in it
  names the permission the app registration needs and the role the account needs. It used to say
  the Azure CLI's token lacked the permission whatever the profile.
- A step refused after a PIM step in the same run activated a role says the role may not have
  taken effect yet, before its own hint: try again later with Re-run failed steps.
- My runbooks: a hunt step can be filled from the library with From library on its card: its
  name, description, query, time range and workspace. Over a query typed, it asks first. Add to
  runbook on the Hunting page now brings a library hunt's name and description too.
- My runbooks: Duplicate on each step's card puts a copy after it, with its settings and, where it
  still makes sense, its run condition and columns.
- My runbooks: a step taken out can be put back with Undo, above the steps and in the note that
  says it was removed, where it was and with its settings.
- My runbooks: Make a copy, on the menu of one of your own runbooks and in the rail, opens a copy
  not saved, as copying a team runbook does.
- My runbooks: a new, empty runbook offers runbooks to Start from: a morning check, a device
  investigation, a weekly check and a shift handover, with the role, workspaces and Jira left to
  pick.

## 0.2.0

- Runbooks: a Create Jira issue step takes a summary, a description, a priority and an assignee
  of its own, and Add Jira comment a comment of its own. The text goes above the check results,
  which can be left out, and may name what the runbook asks for at Run, `{date}` and
  `{runbook}`, filled in when it runs. The builder picks the priority from the issue type's own
  and the assignee from the people who can be assigned the project's issues (or Automatic,
  Unassigned or Me), and previews the summary as it will be created. Until now every issue was
  titled with the runbook's name, and every comment and description was the check results alone.
- Runbooks: a Create Jira issue step can raise an issue only if none with its summary is open,
  in place of once a day. Its issue type's create screen is read first: a type that requires a
  field a runbook can't set, or a priority it doesn't have, stops the step before anything is
  created, and the builder says the same before the runbook is saved.
- The PIM step in My runbooks reads the picked role's PIM settings. **Maximum** says how long the
  role allows ("Maximum (4 hours)"), a longer duration can't be chosen, and one kept from the
  file that is too long, a missing ticket number the role requires, or a reason PIM would refuse
  keeps the runbook from being saved, with the step's number. A role that requires approval says
  under it what a run does at the step. Settings that couldn't be read are said there and stop
  nothing.
- A PIM step takes a ticket number and ticket system (`ticket`, `ticket_system`), sent with the
  activation: a role whose policy requires ticket information can now be activated by a runbook.
- A PIM step whose activation PIM took but is still setting up reads the role again for up to 25
  seconds, and passes once it is active. A step, or a PIM page review, that finds your own
  activation still in progress sends no second request: the step fails saying the activation is
  in progress, and the PIM page skips the role. It used to send the activation again.
- The time a PIM step says a role ends is in the time zone chosen in Settings, with its offset
  ("ends 09:30 UTC+01:00"), on team runbooks too.
- My runbooks: closing the window, or Windows signing out or shutting down, with a runbook not
  saved now asks Save, Don't save or Cancel on the page, as starting or opening another runbook
  does. It used to close and lose the changes. The question has a Save button of its own, and
  Discard and Keep editing are now Don't save and Cancel.
- My runbooks: a runbook that waits otherwise than its order gives (a team runbook copied, one
  imported or typed as JSON) says which steps Save changes, beside Save and on each of their
  cards, before it is saved. JSON typed that Save would write differently says so, with Show what
  Save writes. They used to be changed without a word.
- My runbooks: every step has a Description, saved as its purpose and shown on the runbook's page.
  A team runbook's step descriptions were kept but could not be changed.
- My runbooks: a new hunt, or one sent from Hunting, starts on No results, as the other checks do,
  so what it finds is a warning. It started on Any.
- My runbooks: a closed list (a role, a workspace, a profile) no longer changes at Up, Down or a
  letter: the key opens the list, and Enter takes the choice.
- My runbooks: time ranges say 1 hour, 24 hours, 7 days and 30 days, as the other chips do; the
  Jira steps to add say to add a Jira site on a profile without one; a long step name to add
  wraps rather than being cut; and what keeps a runbook from being saved is read out by a screen
  reader as it changes.
- Runbooks: a check that couldn't read everything (an approvals area, a key vault or a
  subscription it couldn't read, an alerts check that stopped at 1,000, partial results from Log
  Analytics, or no subscription to read) now always ends with a warning and never counts as
  finding none, so a step that runs only if it found none doesn't run. A hunt or an ingestion
  check given partial results says what Log Analytics said in its summary, which a Jira record
  carries. Defender for Cloud's summary now reads "Couldn't read 1 of 2 subscriptions."
- Runbooks: Re-run from this step is now Re-run failed steps, which is what it always did: it
  runs every step that failed or was cancelled, and the steps skipped behind them. The hints and
  the run's summary name it so.
- Runbooks: Re-run failed steps isn't offered once an input has been changed since the run, which
  it would not have used, nor after midnight, when a sign-in or a role it kept may no longer
  hold. The summary says why, and Run starts again. Each run, a re-run included, also asks again
  for a sign-in an earlier run was refused, so `az login` in a terminal is picked up without
  restarting the app.
- Runbooks: Copy report and Save report write each value in a step's table as code, and escape
  URLs, `www.` addresses and email addresses elsewhere, so nothing from the tenant becomes a link
  in GitHub-style Markdown. The report's summary says how the run went, without what to do next
  on the page.
- Runbooks: a run in which every step was disabled says "No steps ran." where it said "0 of 0 steps
  succeeded. Fix the failed step...". A step with a warning reads "Warning after 2 s", not
  "Warning in 2 s". The help lists all 14 step types.
- Settings, Times: the device's time zone is no longer shown in double brackets.
- A little motion, as Windows allows: buttons, chips and the rail ease to their hover, pressed and
  chosen looks (a chip gains a hover edge); a page, a chosen step, the command palette, the
  profile picker, menus, drop-downs, the (?) and notes fade in as they open; and the dot of a
  sign-in being checked, a running step's mark and a busy page's dot breathe while it lasts. With
  Windows' animation effects off, or over Remote Desktop, nothing moves.
- My runbooks draws the runbook being built as a workflow across the top of the page, as a
  runbook's own page does: a box for each step in the column it runs in, with arrows from the
  steps it waits for. It is drawn from what Save writes, so it shows the order the runbook will
  run in, and it changes as steps are added, moved or taken out and run conditions are set.
  Choosing a box opens that step. It takes no more than about a third of the page's height and
  scrolls past that; in a window too short for it and the steps, as on a small laptop screen, it
  is hidden, and each step's card still shows its number and run condition.
- The status bar no longer says "The settings file has changed." about the file the welcome
  page's form has just written and opened, or after a save that changed nothing. It says so only
  while the file holds something other than what the app was opened on, and stops when a change
  is put back.
- Sign in, in the header, now signs in a profile that uses the Azure CLI: it runs
  `az login --tenant` for the profile's tenant, the Azure CLI opens your browser, and the app
  checks the sign-in again when it ends. It used to say to run the command in a terminal and do
  nothing. Cancel, beside it while it waits, gives the sign-in up, as does five minutes without
  an answer. A sign-in that fails says so with Entra's error code, and Sign in stays there to
  try again. The app never shows what the Azure CLI prints, and never reads its token store.
- Filters: pressing the chip already chosen leaves it chosen on every page. On 16 pages (the
  time range on Incidents, Alerts and Hunting, the status and severity rows and others) it
  looked unchosen while its filter still applied. A screen reader's Toggle on a chip now chooses
  it, where it changed the look and did nothing.
- The Daily checks page is gone from a profile whose settings file has no runbooks: it only said
  how to write one by hand, and runbooks are made on the My runbooks page. When the file's
  runbooks can't be used, a Team runbooks page still says what was wrong.
- Cases shows `$ ldo xdr cases` above its title, as the other pages show their command, in place
  of the Graph request it reads.
- Runbooks: a Jira comment or raised issue is kept to a length Jira takes. A long value in a row
  (an encoded command line, say) is cut at 300 characters and ends "...", and rows there is no
  room for are counted, not listed; a record over Jira's limit used to be refused on every run.
  A check that did not run has a line saying so and the totals say how many ran, where it was
  left out of the record and still counted.
- Runbooks: a raised issue's summary always ends with the day. One too long for Jira lost the
  day when it was cut, so the next day's run found the same summary and raised nothing.
- Runbooks: a run cancelled while a Jira comment or issue was being sent keeps it, and the step
  names the issue, where it showed as cancelled although Jira had taken it.
- Runbooks: an alerts check chooses by its severity and status before it keeps the newest 1,000,
  so an open high alert is no longer left out behind a thousand newer ones that are resolved or
  less severe. A read that may have left some out says so in its summary and never counts as
  finding none.
- Runbooks: an approvals check that could not read an area, and an expiry check that could not
  read a key vault, say so in their summaries, which is what a Jira record carries ("No requests
  pending your approval in Entra roles and PIM for Groups. Couldn't read Azure roles."). A
  Defender for Cloud check that finds no subscription says that nothing was checked.
- Runbooks: a PIM step for a role whose policy requires ticket information says that a runbook
  can't send one, and to activate the role on the PIM page and re-run from the step. A PIM step
  cancelled before the activation was sent shows as cancelled, not failed.
- My runbooks: a Jira comment or issue waits for a stale tables or a Defender for Cloud check
  before it and adds what it found, as it does for the other checks. It used to start beside
  them and leave them out of what it wrote.
- My runbooks can be worked with the keyboard and a screen reader. A step's heading and each
  runbook on the left are buttons, and a row of chips is a set of radio buttons named with the
  row's label ("Minimum severity: High"). Pressing the chip already chosen leaves it chosen,
  where it used to look unchosen while still being the one used. Move up and Move down are off
  where a step has nowhere to go.
- My runbooks: an empty list says what to pick ("Select a role"), and a new step takes the only
  choice where there is just one role, workspace or Jira project. A list that could not be read
  because you were signed out, or Jira had no API token, is read again once you sign in. A value
  is marked as missing only when its list was read in full: a list read in part marks nothing,
  and a runbook whose sign-in names another profile says whose lists the page shows. What a
  step holds that the profile lacks is said on its card, open or not.
- My runbooks: a raised issue's type has to be one its project has. Picking a project sets the
  type to Task, or to the project's first type when it has no Task, and a type the project lacks
  keeps the runbook from being saved, where it used to fail when run. A stale tables check's
  **Profile default** shows the workspace it stands for and is not offered on a profile without
  one; a step left on it there keeps the runbook from being saved. A **Stale after** written by
  hand that the time range has no room for moves to the longest chip that fits, where an hour
  under the range was saved without saying.
- My runbooks: what keeps a runbook from being saved is shown in full under its name, where it
  was cut short, and Add input and a hunt's Add say why they are off (a name already used, a KQL
  keyword, no room for more). A step's card names the step it depends on by number ("Runs only
  if step 2 (Check alerts) has results"). Labels have room for their words, a value too long for
  its box shows whole in a tooltip, and the box that says a runbook has no steps goes once it
  has one.
- My runbooks: a Sign in step has a **Profile** list in place of a name box. It lists the settings
  file's Microsoft profiles and is set to the open one when the step is added, so a runbook made
  for one tenant runs there and nowhere else: with another profile open, its sign-in fails saying
  which profile it is for, before anything is asked of the tenant, and the steps that wait for it
  are skipped. **Any profile** runs on whichever profile is open, as runbooks did before. A
  runbook written by hand names its profile with a `profile` key on its `sign-in` step. The name
  box on the other steps is labelled Step name.
- Jira: a search reads every page Jira gives a token for, up to the number chosen. It could stop
  after the first page when Jira left `isLast` out of its answer, and show a short list as if it
  were all there was.
- Hunting: a query is given four minutes to answer, as Defender takes up to three, where it was
  given up after 30 seconds and sent again, so a slow query could never finish. A query with no
  answer after four minutes fails once, saying to narrow it, and is not sent again; the same goes
  for a query in a Log Analytics workspace, which used to be sent up to four times. Hunting
  queries are also paced apart from the app's other requests to Microsoft Graph, so a slow hunt
  no longer holds up the PIM, Users or Incidents pages.
- My runbooks: a step's PIM role, Log Analytics workspace, Jira project, issue type and issue are
  picked from lists read from the profile (eligible roles, readable workspaces, Jira's projects and
  open issues), not typed. A value from another profile stays, marked, until another is picked;
  **Refresh** reads a list again.
- The app's text is rewritten as plain UI copy, in the terms Defender, Entra, Azure and Jira use:
  Inputs and Add input in the builder, step states Pending, Succeeded, Failed, Skipped, Cancelled
  and Disabled, a check's result Passed or Warning, run conditions Has results, No results,
  Warning and Passed, Create issue and Add comment for Jira, and errors that say what failed and
  what to do. The made-up tenant's "Look into a device" is now "Device investigation".
- A page's description no longer sits under its title. It is behind a (?) beside the title, which
  opens it as "What's this?"; Escape or a second click closes it.
- Right-clicking one of your own runbooks on the rail offers Edit and Delete. Both open it in the
  builder, and Delete asks first. Before, a runbook could only be deleted by finding it in the
  builder's list.
- Settings has Times: As Windows (this computer's time zone) or UTC. The pages, a runbook's step
  tables and a hunt's results show times in the one chosen; step tables and hunts now show them as
  `2026-12-16 08:52:13` rather than as the service wrote them. A report, a copied or saved table and
  what is sent to Jira keep them in UTC.
- A runbook check's Open Incidents, Open Alerts, Open Devices and Open Expiry show the page set
  as the check was (its window, severity, open only, days quiet, vaults) and read it again, so the
  page shows what the check found.
- A note in the corner about a page has an Open button that shows it: a run that ended while you
  were elsewhere, a shift start, a runbook just saved, or a PIM role about to end.
- Shift start: in Settings, choose a runbook and a time of day. From then, once a day while the app
  is open, a runbook that only reads runs by itself and a note says so; one that changes something
  (a PIM role, a Jira comment or issue) or asks for something at Run is offered in a note that stays,
  and runs only when you press Run. It is not a scheduled task, and never signs you in by itself.
- A runbook can raise a Jira issue: the "Raise a Jira issue" step (`jira-issue`) files a Task, or
  the kind you name, in a project with what the checks before it found, named for the runbook, what
  it was given at Run and the day, with labels of your own. It reads first and raises one a day, so
  running it again changes nothing; with Only if, it raises one only when something was found.
- Runbooks: each check in a run's diagram shows its own icon (the bell for alerts, the hourglass for
  expiry and so on), as the builder's blocks do, where every check showed the hunt's.
- Runbooks: a runbook can ask for something at Run, such as the device to look into, a user, an IP
  address, an incident, a file hash or a line of text. Its page shows a field for each, which says
  what is wrong as it is typed, and Run waits until each is right. Every hunt is given the values
  by name (`where DeviceName =~ device`), as escaped KQL strings before its query, and says what
  it was given. Set it up in the builder under **Asks for at Run**, or with `inputs` in the file.
  The demo has a new runbook, Look into a device, that asks for one.
- Runbooks: a hunt can be given a column of a step before it, such as the devices the alerts check
  found, as a list its query calls by name (`where DeviceName in (alerts_Device)`). Set it under the
  hunt in the builder (**Uses**), or with `use` in the file. The values go before the query as a
  KQL `let`, once each, escaped, at most 1,000. The hunt's panel says what it was given and shows
  the query as sent, and **Open in Hunting** opens that query.
- Runbooks: a step can run only if a step before it found some, found none, needs a look or looks
  fine, such as a deeper hunt only if the alerts check found some. Set it under a step in the
  builder (**Only if**), or with `only_if` in the file. When the answer is no, the step shows Not
  needed, sends nothing, and the steps after it still run.
- Runbooks: a check that reads what a page shows has a button to that page beside its name, to act
  on what it found: Open Incidents, Open Alerts, Open Devices, Open Expiry, Open Approvals, and
  Open PIM on a step that reads your roles.
- Runbooks: a new step kind, `approvals` (**Check approvals** in the builder), lists the PIM
  requests waiting on you to approve them, in Azure, Entra and groups, with who asked, why and for
  how long. It decides nothing: that stays on the Approvals page. Anything waiting needs a look.
- Runbooks: a new step kind, `expiry` (**Check expiry** in the builder), finds the app
  registrations' secrets and certificates, and what the profile's vaults hold, that have ended or
  end within 7, 30 or 90 days (any from 1 to 365 in the file), soonest first, as the Expiry page
  reads them. Anything it finds needs a look, and a vault it could not read is said beside the rest.
- Runbooks: a step that reads and weighs what it finds (a hunt, the incidents, the alerts, the
  devices, what ends soon) is marked Check on its panel. Before, every one was marked Hunt.
- Runbooks: a new step kind, `alerts` (**Check alerts** in the builder), reads Defender for
  Endpoint's alerts over a window, from a severity up, those not resolved unless told otherwise,
  and can expect none, as an incidents check does. Its table goes into a Jira record and a run's
  report like the others'.
- Hunting: **Use in a runbook** puts the query you are working on into the runbook builder as a
  hunt step, at the end of the runbook being built, with its window and workspace. Name it, say
  what it expects, and save.
- Runbooks: in a window too short for the diagram and a step's panel, the page now scrolls, and
  the panel keeps room for its words. Before, it was squeezed to nothing.
- Runbooks: once a run has finished, **Copy report** and **Save report** write it up in Markdown
  for a ticket, a chat or a handover: when it ran, each step with how it went and what came back,
  and each table a step found.
- Runbooks: a step opened under the diagram now has **Copy table**, which copies its rows
  tab-separated with their column names, and, on a hunt step, **Open in Hunting**, which shows its
  query on the Hunting page with its window and workspace, ready to run and take further. The
  step's name is now shortened where room runs short, where before its state was cut off.
- Runbooks: a step's panel scrolls, so nothing in it is cut off in a short window. What the step
  is for and what came back are side by side, then the table it found across the panel's width,
  so its columns can be read, then what it sends. The table shows the first 50 rows with a line
  saying how many there are (Copy table copies them all). Before, a hunt's rows were all drawn
  into a narrow half of the panel that cut them off.
- Hunting: a query put aside when another is opened keeps its own window. Before, it took the
  window of the hunt opened over it.
- My runbooks: a hunt step's query is checked as you type, as on the Hunting page, with Microsoft's
  KQL parser too once it is turned on. What is found is listed under the query, and a mistake that
  would stop the hunt running keeps the runbook from being saved, where before it was found only
  when the runbook ran.
- Hunting can check a query with Microsoft's own KQL parser, Kusto.Language, once you turn on
  **Check queries with Microsoft's KQL parser** in Settings: it is off until then. It finds every
  mistake in the text, which stops the run, and in Defender XDR it checks tables, columns, types
  and Defender's own functions, which warns in amber without stopping it. It is built into the
  app from Microsoft's source under the Apache License 2.0 (not its NuGet package), the Settings
  page says so and shows the licence, and it sends nothing (THIRD-PARTY-NOTICES.md).
- My runbooks: with the code shown, the runbook stays beside it, with the Code button to go back
  to the blocks. Since the page was fitted to a narrow window, the code took the runbook's room
  and left no way back but another page.
- A screen reader now hears what each line of a list is (a step's name and how it stands, a
  role and where it applies, an incident's title) where it heard the name of the code behind it,
  on every page. A tick or button on a line names its line too ("Choose Global Reader,
  Directory", "Remove Hunt"), so the lines no longer sound the same. A box to type in is named
  by its label, with any example as its help, where some had no name at all (the welcome form,
  a decision's reason, the builder's fields) and others were read out as their example
  ("OPS-123", a GUID of zeros). Every page the tests draw is checked for all three.
- A failure the app did not expect now leaves a crash report in its local folder, with tokens
  and passwords taken out, and on the window's thread the app carries on and says where the
  report is, rather than closing without a word.
- A Defender for Cloud step for runbooks, in the builder's blocks and the settings file
  (`defender-for-cloud`): it reads each subscription's secure score and plans, and lists the
  recommendations failing at High (or Medium, or any severity) with the resource each is about,
  marking the run for a look when anything fails. It changes nothing.
- A result table's column names no longer run into each other in a narrow pane, and a value cut
  short shows in full when the pointer rests on it.
- The Setup check tries the way out first, as `ldo network test` does: it asks Entra ID, Graph,
  Resource Manager and Defender for something each answers without a sign-in, through Windows'
  proxy and certificates, and says for each whether it was reached and which way. One not reached
  says what to try: a proxy that wants a sign-in, cannot be reached or will not open the way, no
  way out without a proxy, or a certificate not trusted, naming who issued it.
- Jira: change the issue shown, or several ticked in a search, as `ldo jira assign`,
  `transition`, `label` and `comment` do: give them to you, nobody or someone found by name or
  email in each project, move them to a status by its transition, add and take away labels, and
  add a comment. Each issue is read and the plan reviewed first; one that cannot be changed as
  asked says why and can be left out. Each change is sent once, a refusal stops the rest, and the
  search is run again afterwards. The demo's site has people and a workflow to try it on.
- Jira: search issues with JQL, as `ldo jira issues` does, newest change first and the issues not
  done to start with; read the projects the account can see, as `ldo jira projects` does, and
  choose one to search its issues not done. Results show each issue's status, type, assignee,
  priority and last change; choose one to see it in full, with its reporter, labels and when it
  was made. The demo's Jira site has ten issues in two projects.
- Expiry: a new page listing the credentials that end, soonest first: the secrets and
  certificates on the tenant's app registrations, as `ldo entra app-credentials` does (enterprise
  apps' SAML certificates too when asked), and the secrets, certificates and keys in the Key Vaults
  named, as `ldo keyvault expiry` does. A window of 7, 30 or 90 days, or all, and words typed narrow
  them; those ended or ending are marked, on the rail too. A vault that cannot be read is said with
  why, and the rest are shown. A profile can name its vaults in the settings file (`vaults`). It
  reads dates only, never a secret. The demo has apps and three vaults, one of which refuses.
- Conditional Access: a new page listing every Conditional Access policy, as `ldo entra
  ca-policies` does, by state (on, report-only, off) and words typed, with who and what each
  applies to, what it requires and its session controls. Policies changed in the last week are
  marked, on the rail too. Choose one to see all of it, with names read for its users, groups,
  roles, apps and named locations; a kind of name that cannot be read is said and its ids stay.
  The demo has nine policies.
- Users: a new page that looks someone up in Entra ID by user principal name, object id or
  display name (a name two people share is refused), and shows their account, the groups they
  are in, marked direct or through a group, the directory roles they hold and those PIM makes
  them eligible for, and their sign-ins over the last day, week or month, failures only if you
  like, as `ldo entra user-groups`, `user-roles` and `sign-ins` do. Each part is read on its own,
  so a tenant without P1 or P2 still shows the groups. The demo has people to look up.
- Tables gone quiet: a runbook's `ingestion` step reads a Log Analytics or Sentinel workspace's
  Usage table, as `ldo logs ingestion` does, and needs a look when a table has received nothing
  for longer than its `quiet_after` (24 hours unless given), over a window of 30 days unless
  given. It reads the profile's `workspace` unless it names one, and the builder has a block for
  it. The demo's Friday handover has one, with a firewall's table gone quiet.
- Log Analytics and Microsoft Sentinel workspaces. The Hunting page runs a query in Defender XDR
  or in a workspace, named by its Workspace ID, resource id or name (looked up in Resource
  Manager once), as `ldo logs query --workspace` takes it. A profile's `workspace` key (or the
  CLI's older `workspace_id`) fills the box, and a runbook's hunt step can name a `workspace` to
  run in, in the settings file or the builder. A partial result is kept and says so.
- Requests are paced to each service's published limits: Graph's advanced hunting (45 a minute,
  1,500 an hour), its security alerts and incidents (150 a minute), Identity Protection and
  Conditional Access (one a second), and Defender for Endpoint (100 a minute and 1,500 an hour for
  each operation), with at most four out at once to any service.
- When a service answers 429 or 503, every request to it waits as long as it asked, not only the
  one refused. The Diagnostics page says how long a request waited for its turn.
- The code side of My runbooks can be typed into: JSON typed or pasted there becomes the steps
  once it reads as one runbook, and says what is wrong under the box until then.
- **Export...** and **Import...** on My runbooks: save a runbook you built to a file, and open
  one someone else exported. An imported runbook opens not saved, for you to look over first.
- The app has its own icon, the prompt and cursor of its mark, in the title bar, the taskbar and
  Explorer, where .NET's was; drawn bolder at the small sizes so it stays clear.
- The header's search box is centred on the window, not on the room between its sides, and
  shrinks rather than meeting them in a narrow window.
- Tags (a severity, a state, a filter, the search box) are rectangles with small corners
  rather than rounded bubbles.
- A light theme. Settings has Theme: As Windows (the default, which follows Windows' own light
  or dark setting for apps as it changes), Light or Dark, and the whole window, title bar
  included, is drawn again at once. While one of Windows' contrast themes is on, the app is
  drawn in its colours instead, as Windows asks.
- Code colours: the app's own, Soft, Colour-blind safe (Okabe and Ito's colours, told apart with
  any common colour blindness) or Plain, each shown on a line of KQL as it is chosen. Comments
  are in italics in all of them, so they are set apart by more than colour.
- Every colour, in both themes and with every set of code colours, meets WCAG 2.2's AA contrast:
  tests check each pair of words and ground. The dark theme's quietest text and red on its tint
  are a little lighter for it.
- Fonts and text size. Settings has Text font (the app's own, then those made for reading, such
  as Verdana and Sitka Text, each shown in its own face), Code font (the app's own, then
  fixed-width ones such as Consolas) and Text size: it follows Windows' own (Accessibility, Text size)
  until you choose with minus and plus, from 90% to 200%, and As Windows follows it again. Pages
  reflow to the larger text rather than cutting words off: buttons and boxes grow with it.
- The theme, the code colours, the fonts and the text size are kept with the zoom in `look.json`;
  one written by an earlier version keeps its zoom.

- On the rail, drag one of your own runbooks onto a folder, or onto a runbook in one, to move it
  there, and onto My runbooks to take it out of its folder; where it would go is lit as it is
  dragged. Right-click My runbooks or a folder for a new, empty folder, named as it is made.
- In the builder, a drag can no longer begin while another is under way, nor from a mouse move
  after a press somewhere else.
- Ctrl+K, Ctrl+P and the zoom keys work as soon as the app opens. They belonged to the frame
  inside the window, so they did nothing until something in it had been clicked.
- The builder fits a narrow window, down to one snapped to half a 1920 screen: below 1000 pixels
  your runbooks go above the runbook in a row that wraps, and Save and Code above its name, so
  the name and the steps keep their room. The name box is read out by name to a screen reader.
- Every control on every page now has a name a screen reader says: boxes are named by their
  label or hint (the filters, the palette's and the profiles' boxes, the hunt's query, the Jira
  token, the device checks' boxes), and the header's search, Jira and profile buttons, the status
  bar's diagnostics, and buttons drawn with an icon and words (Refresh, Run) by their words, and
  the runbook's diagram and the diagnostics' requests by what they hold. Text with nothing to
  say, and lists with nothing in them, are put away rather than left as empty places a screen
  reader stops on. UI tests walk every page and fail on a control with no name, or on anything
  Microsoft's own accessibility rules (Axe.Windows, as Accessibility Insights runs them) find.
- The app is a little smaller: WPF's own messages in 13 other languages are left out (9 MB
  unpacked, about 3 MB in the package), as the app is in English.
- UI tests now start the published demo on CI's Windows runner and drive it with the real mouse
  and keyboard, in place of the click-through script: the rail, its menus and folders, dragging
  runbooks between folders, the builder's steps clicked and dragged, and the palette opened as
  the app opens. They keep pictures of the app's window, and skip themselves anywhere but CI
  unless asked: `just ui-test` runs them on your own Windows, and stops rather than type into
  another program you click into.
- The app no longer stops as the first note shows in the corner. A note's frame had no UI
  Automation peer, so reading it out to a screen reader asked for one and got nothing; notes are
  now drawn in a frame a screen reader sees, so they are read out as they come, as was meant.
  CI's click-through of the demo now makes a note too.
- The app no longer stops as it opens, on a profile or the demo, nor a few seconds after a note
  shows. It was made, and its first reads begun, before WPF had given its thread a context to
  come back to, so the incident queue's answer, and a note closing itself, changed the window from
  another thread, which WPF answers by stopping the app. The thread now has WPF's context before
  anything is made. CI also starts the published demo on Windows now, and fails if it stops or
  shows no window: every test starts inside WPF, so none of them could see this.
- The rail is in three sections (Workspace, Runbooks and App) and scrolls when it is longer than
  the window. Runbooks can be pinned to the top, the team's runbooks are a group that opens and
  closes, and your own sit under My runbooks, whose chevron opens and closes them, in folders of
  your own: right-click a runbook to pin it or move it to a folder (or a new one, named as it is
  made), and a folder to rename or delete it. The layout is kept in `rail.json` beside the
  settings, the same on every profile, and showing a runbook inside a closed group opens it.
- The status bar says which build is running: the commit it was made from (`dev` and the short
  commit) between releases, and the version for a release. Settings give the version and the
  whole commit, and copy them with the runtime. A release is marked as one only when it is built
  from its own tag, and the release workflow checks it was.
- A Cases page lists Defender XDR's cases through Graph's beta case management: those Defender
  made for incidents and those people made, the latest changed first, each with its worst service
  level (breached, at risk with the time left, on track, met), who has it and its status. Those
  breached are marked on the page and the rail. Narrow them to those breached or at risk, those
  nobody has, or by kind and words typed. Choose one for its facts and service levels, its tasks
  still to do first and its comments and audit log, read when it is chosen, to copy its ID, or to
  open an incident's case in the Defender portal. It only reads, and needs
  CaseManagement.Read.All and a profile in the public cloud.
- Runbooks come after the app's own pages on the rail: the team's, then My runbooks with your own
  beneath it, then the Setup check. The app opens on the Incidents page. The demo's Windows 11
  daily checks are no longer built in: the demo starts with them saved as the made-up person's
  own runbook, to run, change or delete like any other.
- A Detections page lists the tenant's custom detection rules in Defender XDR, as
  `ldo xdr detections list` and `show` do, through Graph's beta: each rule's status, schedule,
  alert, tactics and query, narrowed by status and words typed, with those Defender turned off
  itself marked on the page and the rail. Choose one for the rest of it, to copy its query or
  open it on the Hunting page, and to see it as the YAML
  terraform-msgraph-xdr-custom-detection-rules reads, as `show --yaml` writes it, with what to
  review first. Copy or save that YAML, or export the rules shown into a folder, a file each, as
  `export` does: ids kept or not, and files already there kept unless asked. It only reads the
  tenant.
- A Client analyzer page shows what MDE Client Analyzer results found, as `ldo xdr analyzer`
  does: the zips the analyzer writes on Windows, Linux or macOS, their folders or their XML,
  opened or dropped on the page and read on this computer, with nothing sent. Each device's
  findings come errors first, narrowed by severity, device or words, with what to do about each
  and a copy to paste into a ticket, or its facts. A result too large, or XML declaring a
  document type, is refused.
- A Pivot page finds where IP addresses, file hashes or users were seen, as `ldo xdr pivot`
  does: one hunt over every Defender XDR table with a column for them, with the CLI's query. It
  shows each table and column with how many events and when, says which indicators were seen
  nowhere and which tables and columns the tenant has not got to search, and gives a hunt of
  each sighting's events to copy or open on the Hunting page. It ships a copy of the CLI's
  Defender tables file, from Microsoft's advanced hunting reference.
- A Timeline page shows one device's events from Advanced Hunting, the newest first, as
  `ldo xdr timeline` does: processes, network connections, files, registry, logons, image loads,
  other device events and alerts, over the last hour, day, week or month. The kinds chosen go into
  the query; after a read they and a filter narrow what is shown, with each kind's count. It says
  when the newest 1,000 were reached and when the events come from more than one device of the
  name. Choose an event for its IDs, and copy its detail. The Devices page's **Timeline** button
  opens it on the device chosen. It only reads.
- An Indicators page lists the tenant's custom indicators in Defender for Endpoint, as
  `ldo xdr indicators` does, the newest first: what each blocks, allows, warns on or audits,
  narrowed by type and by words typed. An indicator expired, or expiring within a week, is marked,
  and the rail marks the page while one expires within a week. Choose one to see its device
  groups, who made it and its description, and to copy its value. It only reads, though Defender
  has no read-only permission for indicators: the docs say what listing them needs.
- An Alerts page lists the alerts Defender for Endpoint raised in the last day, week or month, the
  newest first, as `ldo xdr alerts` does: open ones or all, at or above a severity, narrowed by
  words typed. Choose one to see its incident, techniques, classification, who has it and its ID.
  The rail marks the page while a high-severity alert is open. It only reads.
- A Device checks page checks a list of devices against what you expect of them, as
  `ldo devices check` does: in Entra (and enabled), onboarded to Defender, active, tagged, in a
  Defender device group, in Entra groups (nested ones counting), enrolled in Intune and compliant.
  Each device is a row and each check a column, with how many meet it, and the results copy as CSV.
  **Watch** checks again every 2, 5 or 15 minutes, only the devices not yet right, until every one
  is, as `ldo devices watch` does. It only reads.
- Device checks can also check Defender Antivirus, as `ldo devices av-signature` does: that its
  signatures are up to date, by Defender's own check, and at least a version given, from one
  Advanced Hunting query a pass.
- A device's groups on the Devices page are read a page of 100 at a time, without a page size,
  which Graph takes there only as an advanced query.
- The device chosen on the Devices page is shown across Defender, Entra ID and Intune, as
  `ldo devices show` does: its Entra objects with how each is joined and the groups it is in, its
  Intune records with their compliance, and a list of what looks wrong across the three (stale
  registrations, a disabled object, a sensor quiet or unhealthy, not compliant, a record linked to
  another Entra device). Intune needs a permission the Azure CLI's sign-in never carries: without
  it, Intune is said to be refused and the rest still shows.
- The Devices page shows what Defender for Endpoint has found on the device chosen: its open
  alerts, newest first, with their incidents, and its vulnerabilities, the most severe first, with
  their CVSS scores and any exploit, as `ldo xdr alerts --device` and `ldo xdr vulns` do.
- A `devices` runbook step lists the devices Defender for Endpoint has not seen for a number of
  days (`older_than`, 30 days when not given), and like a hunt can expect none or some. It is a
  block on the My runbooks page too, so a daily MDE check can be built there.
- A My runbooks page, to build runbooks of your own: drag steps (sign in, a PIM role, an
  incidents check, a hunt, a read of your roles, a Jira check or record) into a flow, move them by
  their grip, set each up on its card, and save. A runbook saved joins the rail after the team's at
  once and runs like theirs; what each step waits for comes from the order, so the checks after a
  role run side by side. **Code** shows the JSON behind it, the settings file's own `runbooks`
  table, to paste into a team's file. A team runbook can be copied to change as your own. They are
  kept in `my-runbooks.json` beside the settings file, which the app still never writes.
- A Devices page: devices in Defender for Endpoint, looked up by host name or FQDN (one, or up to
  200 pasted) as the CLI finds them, FQDN first, then the short name, then a short name's FQDNs,
  or listed when not seen for 7, 30 or 90 days. A name with more than one record shows them all,
  newest first; one not in Defender is marked. A device chosen shows its record, and its Defender
  ID can be copied. It needs a Defender role that can see the devices, and only reads.
- An Incidents page: Defender XDR's incident queue, Sentinel's included, read from Graph over the
  last 30 days, 7 days or 24 hours, open ones or all, most severe first. Severity chips and a
  filter narrow it; an incident chosen shows its alerts, the devices and users they name, its
  comments, and a link to the portal. It needs `SecurityIncident.Read.All`, and only reads.
- Incidents can be changed: **Change** on one, or tick several. One form gives an owner (me,
  nobody or someone named), a status, a classification with its determination, why it was
  resolved, tags to add and take away, and a comment. Review reads each incident first and plans
  only what differs, so a second run sends nothing; each change is sent once, at most 20 in one go,
  and a refusal stops the rest. It needs `SecurityIncident.ReadWrite.All`.
- An `incidents` runbook step reads the queue over a window, open incidents or all, from a
  severity up, and like a hunt can expect none or some. The demo's daily checks now read the
  day's open high incidents beside the hunts, expecting none.
- A README that says what the app is for, how it changes things, and how to install it, with
  pictures that `just pictures` draws again.
- Hunt results can be copied as a table or saved as CSV. A saved cell that a spreadsheet would
  read as a formula gets a `'` in front, so opening the file never runs what a hunt found.
- A hunt library on the Hunting page (Ctrl+O): the team's hunts from a new `hunts` table in the
  settings file, the hunts in its runbooks, and the queries run earlier in the session. Opening one
  never loses an edited query, which is kept as "not run". The team's hunts are in the command
  palette too.
- Hunt results draw only the rows in view, so thousands stay quick; columns are sized to their
  text and scroll sideways; a click on a heading sorts by it (numbers as numbers); and a find box
  keeps the rows holding every word. Copy and Save take the rows as shown.
- Approve or deny several PIM requests at once, under one reason: tick them, review a plan with a
  line for each (any can be left out), and send each once. A request that cannot be read holds
  the plan back until it is left out, and if PIM refuses one the rest are not sent.
- Right-click a hunt result's value to show only its rows or leave them out: a `where` line,
  written in the column's type and escaped as KQL's rules say, is added to the query, which runs
  again. The demo tenant reads those lines too.
- Choose how far back a hunt looks (30 days, 7 days, 24 hours or an hour), sent as Graph's
  `Timespan`; 30 days is Graph's default, so nothing extra is sent for it.
- Turn a runbook step off for yourself: right-click it, or use the button beside its name. A run
  passes over it and the steps after it still run. The choice is kept on this computer, and the
  team's runbook is never changed.
- A runbook with a Jira step now opens on a computer with no Atlassian profile: the step sends
  nothing and passes needing a look, where before the whole runbook was refused.
- A runbook's PIM step for a role you do not hold at all now passes, needing a look, instead of
  failing and holding up the steps after it.
- A note ten minutes before a role you activated ends, and another when it has ended, with the
  PIM page's dot amber in between. Nothing is sent.
- A runbook's hunt step can say what it expects (`"expect": "none"` or `"some"`); one that finds
  otherwise is marked "Needs a look", counted in the run's summary and history, and turns the
  runbook's dot amber.
- A team's hunt or a runbook's hunt step can say how far back it looks (`"window": "24h"`); opening
  it chooses that window, and a query from earlier keeps the window it ran over.
- Record a hunt's results on a Jira issue as a comment, shown exactly as it will be added: the
  issue's comments are read first, one saying the same already sends nothing, and it is sent once.

## 0.1.0

- The repository skeleton: fifteen projects that build with warnings as errors, a first
  window, and the recipes to build, test and run it.
- The engine's first parts: a catalogue for every sentence a person sees, the errors, and
  the rules for when a request may be sent again (a read up to four times, a change only
  when the service said it did not take it).
- A KQL tokenizer and a linter that checks a query's shape before it is sent: strings and
  brackets that never close, and pipes with nothing after them.
- CI on GitHub Actions (a secret scan, the checks on Linux, every test on Windows, a build
  of the app), CodeQL, Dependabot, and a coverage floor of 85%.
- Runbooks: a named set of steps that runs the same way every time. The steps of a stage run
  side by side, a step that fails stops only the steps that need it, and a second run does
  only what did not finish. Each run and each step is a trace span.
- The first pages, over a made-up tenant. Daily checks: one button runs "Windows 11 daily
  checks" (sign in, activate a role, three hunts, record in Jira), drawn as a diagram that
  fills in as it runs, with each step opened by a click to show what it sends and what came
  back. Hunting: a KQL editor that colours the query and checks its shape as it is typed.
  PIM: the roles that can be activated and the ones that are active, with a dry run of what
  an action would do.
- `just screens` draws every page off screen, with no window, and lists the pictures.
- The client every service will be called through. A read is sent up to four times, waiting
  longer each time or as long as the service asks; a change is sent again only when the
  service said it did not take it, so it is never made twice. A token goes to the service's
  own address and nowhere else, no redirect is followed, and a refusal becomes one readable
  line with the service's code and a hint. Lists are read page by page. Each attempt is a
  trace span with no address beyond the host. Nothing calls it yet.
- The rules every change follows. A plan says row by row what would change, what is as asked
  already and what is left alone; a person can leave rows out; it cannot be confirmed when it
  is more than five minutes old, holds a row that could not be planned, or would change more
  than 20 things; and it is confirmed once. Each change is then sent once, in order, and
  after one fails the rest are not attempted. Nothing uses them yet.
- A hunt runner that sends a query to Microsoft Graph's runHuntingQuery through that client,
  and reads the answer into the same table the hunting page and the runbook steps show. A
  refused sign-in says hunting needs ThreatHunting.Read.All. Nothing signs in yet, so the
  app still runs the made-up tenant's hunts.
- The clouds (public, US Government, China) and a tenant profile, and the token cache a
  profile's clients share: a token is kept until five minutes before it expires, one fetch is
  in flight for a resource and every caller waiting gets its outcome, two fetches never run at
  once, and a sign-in that needs a person is remembered until the person signs in. Tokens are
  kept in memory only.
- Signing in, over Azure.Identity: with the Azure CLI's own sign-in (the app never runs
  az login), or in a browser through an app registered in the tenant. A browser never opens by
  itself: a sign-in that needs the person says so, and the person starts it. A lapsed sign-in
  says why, from Entra ID's code (as the other ldo tools do), and a refused one says what to fix
  on the app. Which account a browser profile signed in as is kept, without its tokens, so the
  next start needs no browser.
- A session for each profile: its sign-in, checked without a person (signed in as whom,
  signed out, lapsed, or failed, with what needs the person), signing in only when the person
  asks, and signing out; and its Graph client and hunt runner, sharing its tokens. A changed
  profile gets a new session, so another tenant's tokens are never reused.
- Reading the signed-in person's roles in PIM, in all three areas: Azure resource roles
  through Resource Manager (every scope at once), Entra roles and PIM for Groups through Graph.
  Each role is one row, saying whether it is eligible, active (activated or assigned outright)
  or waiting for approval, with the person's requests newest first. An area that cannot be read
  gives a warning and no rows, and the others are read all the same: a sign-in through the Azure
  CLI, which never has Graph's PIM permissions, still shows the Azure roles. Entra role names
  and group names are read once for a session.
- The checks on what a PIM activation asks, field by field so a form can show each beside its
  field: a reason always (one line, at most 500 characters), whole minutes, a ticket system only
  with a ticket. Durations are read as a person types them (8h, 1h 30m) or as PIM writes them
  (PT8H); a bare number is refused rather than guessed at.
- Reading a role's PIM settings: the longest activation, whether it needs MFA, a reason, a
  ticket or an approver (and who approves), an authentication context, and how long an
  administrator may assign it for. Read from the ids the role's row already carries, so no
  name is looked up. For Azure the answer is searched for the role's own policy, as Microsoft
  documents no filter on that list, and a scope from a reply is checked before it goes into a
  request.
- Planning and sending PIM activations and deactivations of your own roles, on the change rules:
  everything is read before anything is decided, a role already as asked is left alone, and so
  is one waiting for approval, held outright, or activated less than five minutes ago. A role
  that cannot be planned (its settings unread, a time longer than it allows, a ticket it wants)
  says why and blocks the plan. Each request names the person its own area's token is for, an
  app's sign-in is refused, and the body is built when it is sent, so its start is the moment it
  goes. A request is sent once; PIM's answer is kept beside the result, and a refusal that names
  the rule it broke says what to do about it. Nothing is joined to the window yet.
- `docs/differences.md`: where the app deliberately differs from `ldo` and `ldo-go`.
- The made-up tenant now answers over a network of its own, so demo mode can run the real
  engine: it answers what the PIM specification recorded, keeps its role and request lists live,
  and activates and deactivates roles as PIM does (approval where the role's policy wants it,
  and refusing a role active already, one waiting, or one activated less than five minutes ago).
  Its dates move to the day it runs on, and nothing leaves the machine.
- The PIM page runs on the real engine. It reads your roles in Entra ID, Azure and groups, and
  each role's Activate or Deactivate opens a request: give a reason, how long and a ticket,
  Review shows the plan (what Microsoft will check, such as approval and MFA, and why a role is
  left alone or cannot be planned), and Send sends it once and reads the roles again. A plan
  more than five minutes old is reviewed again rather than sent. An area that cannot be read
  says why, and the others are shown. In demo mode all of it runs over the made-up tenant.
- The hunting page runs queries through Microsoft Graph's runHuntingQuery, as `ldo xdr hunt`
  does. A query that fails says why and what to do, and keeps the last table; a running query
  can be stopped. The made-up tenant answers hunts too, its times counted back from now.
- The header shows the profile's sign-in as the engine sees it: who is signed in, or that the
  person must sign in (with a Sign in button), or why signing in cannot work. Clicking it looks
  again. The app looks once as it opens, and never signs in unless asked.
- The Windows 11 daily checks runbook runs the real engine for every step but the Jira record:
  a sign-in step that looks at the sign-in and never starts one, a PIM step that activates
  your own role by its name (it reads first, leaves an active role alone, sends once, and
  fails while the role waits for approval), and the three hunts through Graph. In demo mode
  the made-up tenant answers, each answer taking a moment so the run can be watched.
- PIM reads each area's lists (eligible, active, requests, and Entra's role names) at once
  instead of one after another, so an area takes as long as its slowest list.
- The app opens a real tenant: the default profile of its settings file
  (`%APPDATA%\ldo-dotnet\settings.json`, or under `LDO_DOTNET_HOME`), laid out as the CLI's
  config (a `microsoft` table with `default_profile` and `profiles`) with the CLI's keys
  (`tenant_id`, `auth`, `cloud`, `client_id`, `subscription_id`, `description`). A typo, a key
  the app does not know, or a sign-in method only the CLI has is refused with a line naming the
  key in full, such as `microsoft.profiles.prod.tenant_id`. With no profile, or a file that cannot be used, it opens on a welcome
  page saying where the file goes, what a profile looks like and what was wrong, with a button
  that opens the demo in a second window. `--demo` opens the made-up tenant as before.
- The engine reads Jira Cloud, as `ldo jira` does: an Atlassian profile (`atlassian.profiles`
  in the settings file, with the CLI's `site` and `email`) signs in with its email and an API
  token sent as HTTP Basic. The token is never in the settings file: it is kept in a secret
  store, and one the site refuses is forgotten so it is never sent again. Jira's own error
  messages are shown as they are. A broken `atlassian` table is that vendor's problem alone:
  the Microsoft profiles still open.
- A Jira page, and a Jira pill in the header beside the Microsoft sign-in that opens it. The
  page shows the site and account, whether the site takes the token, a box to paste a new one
  (kept in Windows Credential Manager on this machine, as `ldo-dotnet/atlassian/NAME`), a
  button to forget it, and an issue looked up by its key. With no Atlassian profile it shows
  what to add to the settings file. The demo has a made-up Jira site that starts signed in.
- The daily checks runbook's last step records what the hunts found as a comment on the checks
  issue in Jira, under the same rules as `ldo jira comment --write`: the issue's comments are
  read first, and a comment that says the same already (the same day, the same findings) is
  left alone, so running the runbook again changes nothing; the comment is sent once, never
  again on a timeout. Each check's rows are listed, twenty at most. In the demo the made-up
  site refuses the first read of comments, as a lapsed token would, so the step fails once and
  works when run again from that step.
- Runbooks are written in the settings file, under `runbooks`, from four kinds of step
  (`sign-in`, `pim`, `hunt` and `jira`), each waiting for the steps it names in `after`. Each
  runbook gets a page of its own, first in the list, so a real profile now has its daily checks
  as the demo does. With none, or with runbooks that cannot be used, a daily checks page says
  where the file is, what was wrong (naming the key in full) and what a runbook looks like, and
  the profile's own pages open either way. See [Runbooks](docs/runbooks.md).
- A page's name too long for the list of pages ends in an ellipsis, and shows whole on hover.
- A command palette: Ctrl+K, or the search pill in the header, opens it over the window. It
  finds every page ("Go to PIM") and each page's own command ("Run Windows 11 daily checks",
  "Run the hunting query", "Refresh PIM roles", "Check the Jira sign-in again", and signing in
  to or out of Azure). Every word typed must be in an item's name or where it is, and names
  that start with what was typed come first. Enter or a click runs it, going to its page first;
  the arrows choose; Esc or a click outside closes it.
- A runbook's PIM step reads its area's role lists once, not twice: the lists it found the role
  in are the ones its plan goes on.
- Every span says the code that started it (`code.function.name`, `code.file.path` from the
  repository's root, and `code.line.number`), which the compiler gives, so searching the
  repository for a span's function finds it. A runbook run, and a run of confirmed changes, is
  a trace of its own; the changes' trace links to the span the plan was read in. Each step and
  each change sent says how it ended (`ldo.outcome`, a fixed word), and a failure says the
  error's class and our code for it, never its text.
- Spans can be sent to an OpenTelemetry collector: name it in the settings file
  (`"telemetry": {"otlp": "http://localhost:4318"}`), `https`, or `http` to this computer only.
  Nothing is sent without it, and the demo never sends. See [docs/telemetry.md](docs/telemetry.md).
- Measurements go with the spans: how long each attempt at a request took
  (`http.client.request.duration`, by service, method, host, status and failure), how long each
  runbook step took (`ldo.runbook.step.duration`) and each change sent (`ldo.changes.sent`), by
  how it ended. The collector's address is now its base, as `OTEL_EXPORTER_OTLP_ENDPOINT` is:
  `/v1/traces` and `/v1/metrics` are added to it.
- Each attempt at a request carries, for a diagnostics pane and never for an exporter, what the
  person at the machine may see of it: the whole address, the status, how long it took, the
  service's request id, the Authorization header's scheme (never its value) and a request's body
  to 16 KB. `DiagnosticsRecorder` keeps the last 200 in memory, each with the spans that led to
  it, from the runbook or change run down.
- A Diagnostics page, last in the list: every request the app has sent since it opened, newest
  first, with its time, method, address, status and how long it took, a failure in red. The one
  chosen shows in full: the whole address, which attempt it was, the service's request id, how
  it was reached (each span from the runbook down, with the method, file and line that started
  it) and what was sent. "Copy as curl" puts it on the clipboard as a command for a shell that
  reads the token from `TOKEN` (and a Jira account from `EMAIL`): the token is never in it.
- A run of confirmed changes started inside a runbook step is now a span under that step, still
  linked to where it was planned; started by a click, it is a trace of its own as before.
- The app notices when the settings file changes and offers "Read it again" in the status bar,
  without reading it by itself. Reading it again keeps the page on show and the hunt being typed.
- A click on a PIM role opens its details beside the table: its dates in your own time, its
  PIM settings read when first chosen, what Microsoft will check, and the record as sent, with
  Copy role name and Copy as JSON. A pending request shows the request. The area column went,
  as each area now has its own heading.
- The PIM page has Eligible, Active and Pending tabs with their counts (Ctrl+1 to Ctrl+3), rows
  grouped by area, chips to show and hide Azure, Entra and Groups, Permanent only on the Active
  tab, a filter that matches every word typed (Ctrl+F), and Clear filters. Each tab keeps its own
  choices. Long tables scroll inside their card, under a thin dark scroll bar.
- Notes in the corner of the window: a run that ends while you are on another page, each role a
  PIM request was sent for, and the settings file read again. A failure stays until closed.
- The status bar counts the requests since the app opened and how many failed, and opens the
  Diagnostics page on a click; a failure not yet looked at puts a red dot beside Diagnostics.
- Read the settings file again without closing the app, from the welcome page, the daily
  checks page or the command palette: it opens on the profile you were on, and is refused while
  a runbook runs or a PIM request is open.
- Switch between the settings file's profiles from the profile button at the top right, Ctrl+P
  or the command palette. Each profile keeps its own pages, shown as they were left on a switch
  back; Jira and Diagnostics are shared. A switch is refused while a runbook runs or a PIM
  request is open. The demo has a second profile to try it on.
- A dot beside each runbook in the list of pages says how today's checks went: green when
  today's last run finished, red when a step failed, amber when it was stopped, violet while it
  runs, and none when it has not run today. Resting the pointer on it says the same in words.
- A runbook run can be stopped part way: what is running stops, nothing more starts, what
  finished is kept, and Run again finishes the rest. The run is kept as stopped.
- A request that times out inside a runbook step now fails that step alone; before, it ended
  the whole run as though the person had stopped it.
- Each runbook keeps its last 30 runs on this computer. Its page lists them (when, in your own
  time, how many steps succeeded, how long it took, the first step that failed and why) and,
  before a run, says whether the checks have run today.
- Each page's command (checking the sign-in, signing in and out, running a hunt, refreshing,
  reviewing and sending PIM, checking Jira, giving it a token, looking up an issue) is a trace of
  its own on the source `LibreDevOps.Ldo.App`, so the Diagnostics page and a collector say which
  button each request came from.
- A Settings page at the end of the rail: the zoom (80% to 200%, also on Ctrl and `=`, `-`
  and `0`), kept for the next start in `look.json`; every key the app answers to; and the
  version and runtime, copied for a bug report in one click.
- The search box in the header shrinks in a narrow or zoomed window rather than lying under
  the profile and Jira chips.
- Several PIM roles in one request: tick them on the Eligible or Active tab (Space, or Ctrl+A for
  every role showing) and press the bar's button (or Ctrl+Enter). A role that cannot be planned
  can be left out so the rest are sent, and stays ticked for the next go. Ctrl+C copies the
  ticked roles as tab-separated text.
- A PIM request opens over the page, dimmed behind it, rather than above the table, so a long
  plan no longer pushes the roles out of sight. Its send button says what it will do, and it
  says why it cannot be sent while it cannot.
- A release workflow: a signed tag (`just release 0.1.0`) is checked again, then the app CI built
  is published as a zip with its checksum and build provenance, with the version's changelog
  section as the notes.
- A Setup check runbook in every profile, which changes nothing: it looks at the sign-in, reads
  PIM in every area, asks hunting a one-row question and checks the Jira token, each failing with
  what is missing. Two new step kinds that only read, `pim-read` and `jira-check`, can go in a
  team's own runbooks too.
- With no settings file, the welcome page has a form for a first profile (tenant, sign-in, and a
  Jira site if used) that shows the file as it is filled in, checks it with the app's own reader,
  writes it only where there is none, and opens the app on it.
- An Approvals page: the PIM requests in every area waiting on you to approve them, who asked,
  for what, where, for how long and how long ago, with everything a request asked for beside
  it. The rail marks it while anything waits.
- Approve and Deny on the Approvals page: a reason, then a plan read from the request's approval
  (sent only when your step is in progress, nothing when you decided it already), then the
  decision sent once. Uses Graph beta for Entra roles and groups and an Azure preview API for
  Azure roles.
- PIM's area headings fold their rows away and open them again, on every tab and after a
  refresh; rows folded away are unticked. The approvals table shows a long role or scope in full
  on hover.
