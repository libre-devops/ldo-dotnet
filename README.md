<div align="center">

<a href="https://libredevops.org">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://libredevops.org/assets/libre-devops-white.png">
    <img alt="Libre DevOps" src="https://libredevops.org/assets/libre-devops-black.png" width="320">
  </picture>
</a>

# My SOC Shift

A Windows desktop app that runs a security team's daily checks on rails, with real .NET behind every click.

[![Lint and Test](https://github.com/libre-devops/my-soc-shift/actions/workflows/ci.yml/badge.svg)](https://github.com/libre-devops/my-soc-shift/actions/workflows/ci.yml)
[![CodeQL](https://github.com/libre-devops/my-soc-shift/actions/workflows/codeql.yml/badge.svg)](https://github.com/libre-devops/my-soc-shift/actions/workflows/codeql.yml)
[![Security](https://github.com/libre-devops/my-soc-shift/actions/workflows/security.yml/badge.svg)](https://github.com/libre-devops/my-soc-shift/actions/workflows/security.yml)
[![Release](https://img.shields.io/github/v/release/libre-devops/my-soc-shift?label=release&color=1793D1)](https://github.com/libre-devops/my-soc-shift/releases)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](global.json)
[![Windows](https://img.shields.io/badge/Windows-WPF-0078D4?logo=windows&logoColor=white)](src/LibreDevOps.Ldo.Desktop)
[![Licence: MIT](https://img.shields.io/badge/licence-MIT-blue.svg)](LICENSE)

</div>

---

A threat hunter's morning is the same every day: sign in to Azure, activate a role in PIM, run
the team's hunts in Defender, and write down what they found in Jira. My SOC Shift puts that in
one window as a runbook: a named set of steps, drawn as a diagram, run with one button, each
step opened with a click to show what it sent and what came back. A step that fails (a Jira
token that has expired) stops only the steps that need it, and a second run does only what did
not finish.

It is not a copy of the Defender portal. It orchestrates the checks a team has agreed, the same
way every time, on code that can be read, tested and traced. Each click runs C# in the same
process, and every step and request is an OpenTelemetry span. It signs in as you, through the
Azure CLI or the browser, and can do only what you can.

Its tests run against a made-up tenant, and it has been run on a real one with Microsoft 365 E5.
The repository and the program were called ldo-dotnet, and the code, its folders and its settings
still are.

---

## What it does

| Page | What it is for |
|---|---|
| Runbooks | The team's daily checks, written in the settings file (sign-in, PIM, hunts, pivots, incidents, cases, alerts, devices, detection rules, Conditional Access, tables gone quiet, Defender for Cloud, your team's own APIs, manual checks and Jira), with a Preview that sends nothing and schedules for the days and times you choose, and a built-in Setup check that changes nothing and says what is missing, from the proxy and certificates on the way out to a permission. |
| My runbooks | Your own runbooks, built by dragging steps (a PIM role, an incidents check, hunts, a manual check, a Jira record) into a flow and setting each up, each one tried on its own (Run step, or Preview step for one that changes something), then saved to the rail. The JSON behind each is shown as you build, ready to paste into a team's settings file. |
| Incidents | Defender XDR's incident queue, Sentinel's included, most severe first: over a window, open ones or all, narrowed by severity and by what they name, with each incident's alerts and the devices and users in them. Take, resolve, classify, tag or comment on one or several, each read first and the plan reviewed before anything is sent. |
| Cases | Defender XDR's cases, those made for incidents and those people made, by how each stands against its service levels (breached, at risk, on track), narrowed to those breached or unassigned, and the one chosen with its tasks still to do, its comments and audit log, and a link to the incident in Defender. |
| Alerts | The alerts Defender for Endpoint raised in the last day, week or month, newest first: open ones or all, at or above a severity, narrowed by words typed, and the one chosen with its incident, techniques, classification and ID. |
| Indicators | The tenant's custom indicators in Defender for Endpoint, newest first: what each blocks, allows, warns on or audits, by type and words typed, with those expired or expiring within a week marked, and the one chosen with its device groups, maker and value to copy. |
| Devices | Devices in Defender for Endpoint, looked up by name (one or a pasted list) or listed when not seen for 7, 30 or 90 days, with every record a name has, and for the one chosen what looks wrong across Defender, Entra and Intune, its open alerts and vulnerabilities, its Entra objects and groups, and its Intune records. |
| Device checks | A list of devices checked against what you expect of them in Entra, Defender and Intune (in Entra, onboarded, active, tags, device groups, Entra groups, enrolled, compliant, antivirus up to date, a signature version), once or watched every few minutes until every one is right, a column a check, copied as CSV. |
| Client analyzer | What MDE Client Analyzer results found, device by device: the zips the analyzer writes on Windows, Linux or macOS, opened or dropped on the page and read on this computer. Each device's findings errors first, narrowed by severity, device or words, with what to do about each and a copy for a ticket, or its facts. |
| Timeline | One device's events from Advanced Hunting, newest first: processes, network, files, registry, logons, image loads, other events and alerts, over the last hour, day, week or month, narrowed by kind and words typed, and the one chosen with its IDs. Opened from the Devices page too. |
| Pivot | Where IP addresses, file hashes or users were seen: one hunt over every Defender XDR table with a column for them, each table and column with how many events and when, which indicators were seen nowhere and what the tenant has not got to search, and a hunt of each sighting's events to copy or open. |
| Users | Someone in Entra ID, looked up by user principal name, object id or display name: their account, the groups they are in (directly or through a group), the directory roles they hold or can activate through PIM, and their sign-ins over the last day, week or month, failures only if you like. |
| Conditional Access | Every Conditional Access policy: its state, who and what it applies to, what it requires and its session controls, narrowed by state and words typed, with those changed in the last week marked, and the one chosen in full with names for its users, groups, roles, apps and locations. |
| Expiry | The secrets and certificates on the tenant's app registrations (and enterprise apps when asked) and what the Key Vaults named hold, soonest to end first, narrowed by how far ahead and words typed, with those ended or ending marked, and a vault that cannot be read said beside the rest. |
| Detections | The tenant's custom detection rules, with those Defender turned off itself marked: each with its schedule, alert, tactics and query (copied or opened in Hunting), and as the YAML terraform-msgraph-xdr-custom-detection-rules reads, copied, saved, or the rules shown exported into a folder a file each. |
| Hunting | A KQL editor that colours the query and checks its shape as you type, and runs it in Defender's advanced hunting over the window you choose. The team's hunts are a Ctrl+O away; results sort, narrow the query from a right-click, copy as a table, save as CSV, or go on a Jira issue as a comment. |
| PIM | Your roles in Azure, Entra and PIM for Groups: eligible, active and pending, filtered and grouped. Activate or deactivate several at once. |
| Approvals | The PIM requests in every area waiting on you, who asked and for what, and approving or denying them. |
| Jira | The Jira site the runbooks record in, and whether its token still works. Search issues with JQL or by project, open one to see all of it, and change one or several ticked: who has them, their status, labels and a comment, with the plan reviewed before anything is sent. |
| Diagnostics | Every request the app sent, how long it took and what came back, and any one copied as a curl command. |
| Settings | Zoom, the theme (as Windows, light or dark), the code colours, the fonts and text size, the version, and every key the settings file takes. |

Open it with `--demo`, or **Open the demo** on the welcome page or the Settings page, to look round a
made-up tenant (Contoso) without signing in to anything.
On your own tenant it opens on a settings file: [Profiles](docs/profiles.md#on-your-own-tenant)
says how to make the first one, how to sign in, what an app registration needs, and
[how to add a browser sign-in](docs/profiles.md#adding-a-browser-sign-in-later) to an Azure CLI one later.

![A runbook of your own after a run: the demo's saved Windows 11 daily checks sign in, activate a role, check four things side by side, then record in Jira](docs/images/runs-recorded.png)

<details>
<summary>More pictures</summary>

![The hunting page, with a KQL query and its results](docs/images/hunt.png)

![The incidents page: the queue most severe first, and one incident with its alerts](docs/images/incidents.png)

![Changing two incidents: each read first, and only what differs planned before it is sent](docs/images/triage-plan.png)

![The cases page: six cases by service level, one breached and one at risk, and one chosen with its tasks and activity](docs/images/cases.png)

![The devices page: names looked up in Defender, one not found, and the one chosen with its open alerts and vulnerabilities](docs/images/devices.png)

![The alerts page: the week's alerts, newest first, and one chosen with the rest of it](docs/images/alerts.png)

![The indicators page: each custom indicator with what it does and when it expires, and one chosen](docs/images/indicators.png)

![The timeline page: a device's events of the last day, newest first, with each kind's count and one alert chosen](docs/images/timeline.png)

![The client analyzer page: three devices' results, their findings errors first, and one chosen with what to do about it](docs/images/analyzer.png)

![The pivot page: where four addresses were seen, by table and column, with a hunt of one sighting's events](docs/images/pivot.png)

![The detections page: the tenant's custom detection rules, one turned off by Defender, and one chosen with its query and as YAML for Terraform](docs/images/detections.png)

![Device checks: five devices checked against Entra, Defender, an Entra group and Intune, a column a check](docs/images/device-checks.png)

![Building a runbook of your own: steps dragged in from the right, one opened to set it up](docs/images/builder.png)

![The PIM page, with roles grouped by area](docs/images/pim.png)

![Approving a colleague's PIM request: a reason, then the plan, then the decision sent once](docs/images/approvals-decision.png)

</details>

---

## How it changes things

It reads unless you ask it to change something. The few things that change a tenant or a site
(activating and deactivating your own PIM roles, approving and denying requests waiting on you,
and adding a comment to a Jira issue, from a runbook or with a hunt's results) all follow the
same rules:

- it reads everything first and plans, row by row, what it would change, leaving alone what is
  already as asked, so a second run changes nothing, apart from a runbook's Jira comment, which
  each run adds;
- on the PIM, Approvals and Hunting pages nothing is sent until you have seen the plan and confirmed it,
  and a plan more than five minutes old is read again; in a runbook, the team wrote the steps
  down beforehand, and pressing Run is the go-ahead;
- a change is sent once: if the answer is lost, it is never sent a second time;
- no more than 20 changes go in one plan.

Tokens are never shown or logged. Microsoft sign-ins go through Azure.Identity, with the Azure
CLI's own sign-in or the browser; a Jira API token, and the password or token of an API a runbook
reads, are kept in Windows Credential Manager. Credential Manager can lose a change made at the
same moment as another program's, so each save or removal is read back a moment later and made
again if it didn't stick, in a turn the ldo tools share. The app sends nothing anywhere you have not set it
to: your tenant, your Jira site, the APIs you name in the settings file, and an OpenTelemetry
collector only if you name one.

---

## Install

Install it free from the
[Microsoft Store](https://apps.microsoft.com/detail/9MWN4SMS4LLQ), which keeps it up to date and
brings its own .NET runtime. Or download `my-soc-shift-<version>-win-x64.zip` from
[Releases](https://github.com/libre-devops/my-soc-shift/releases), unzip it, and run
`LibreDevOps.Ldo.Desktop.exe`. It needs the
[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

The Microsoft Store's copy is signed by Microsoft. The zip isn't code-signed, so Windows
SmartScreen may warn the first time it runs. Each release has a `SHA256SUMS` file and build
provenance from GitHub, so you can check that the zip is the one CI built:

```bash
gh attestation verify my-soc-shift-1.0.0-win-x64.zip --repo libre-devops/my-soc-shift
```

With no settings file, the app opens on a welcome page with a form for your first profile.

---

## Build it

You need the .NET 10 SDK and [just](https://github.com/casey/just). The app runs on Windows; it
builds and most of its tests run on Linux too, which is how it is developed (in WSL, running the
WPF tests on the Windows side). Microsoft's KQL parser is built from its source in a submodule, so
clone with `git clone --recurse-submodules`, or run `just submodules` in a clone made without it.

```bash
just submodules    # fetch the source the build needs from other repositories, once after a clone
just build         # build every project
just test          # the tests that run on Linux
just test-windows  # the WPF tests, on Windows, with no window shown
just check         # every check CI runs
just run           # build the app and open its window
just demo          # the same, over the made-up tenant
just screens       # draw every page off screen, with no window, and list the pictures
```

---

## Docs

- [Profiles](docs/profiles.md): the tenants the app signs in to, the first profile, running on
  your own tenant with the permissions an app registration needs, and switching between them.
- [Trying it on a test tenant](deploy/README.md): what each page needs in a new tenant, and the
  Terraform that makes some of it.
- [Runbooks](docs/runbooks.md): the day's checks, written in the settings file or built on the
  My runbooks page, and the Setup check.
- [Incidents](docs/incidents.md): Defender XDR's queue, what it shows, changing incidents, and
  the permissions they need.
- [Cases](docs/cases.md): Defender XDR's cases and their service levels, tasks and activity, and
  what reading them needs.
- [Alerts](docs/alerts.md): the alerts Defender for Endpoint raised lately, and what reading them
  needs.
- [Indicators](docs/indicators.md): the tenant's custom indicators in Defender for Endpoint, and
  why listing them needs a permission that could change them.
- [Devices](docs/devices.md): looking devices up in Defender for Endpoint, those not seen
  lately, a device across Defender, Entra and Intune, checking a list of devices against what is
  expected of them, and what reading them needs.
- [Client analyzer](docs/analyzer.md): what MDE Client Analyzer results found, opened or dropped
  on the page and read on this computer.
- [Timeline](docs/timeline.md): one device's events from Advanced Hunting, the kinds asked for,
  and what the portal's own timeline has that this cannot.
- [Pivot](docs/pivot.md): where addresses, hashes or users were seen, which tables and columns
  are searched, and how "not seen" is told from "not searched".
- [Users](docs/users.md): someone in Entra ID, their groups, roles and sign-ins, and what reading
  each needs.
- [Conditional Access](docs/conditional-access.md): the tenant's policies, the one chosen in full,
  and what reading them needs.
- [Expiry](docs/expiry.md): app credentials and Key Vault items ending soon, the vaults read and
  why only those named, and what reading each needs.
- [Jira](docs/jira.md): the site and its token, searching issues with JQL or by project, changing
  them, what each change needs, and what the demo's site does.
- [Detections](docs/detections.md): the tenant's custom detection rules, those Defender turned
  off, and exporting them as YAML for Terraform.
- [Hunting](docs/hunting.md): the KQL editor, its checks, the team's hunts, and copying or saving
  the results.
- [PIM](docs/pim.md): the tabs, the filter, acting on several roles, and approving requests.
- [Telemetry](docs/telemetry.md): sending spans and metrics to an OpenTelemetry collector, and
  what they hold.
- [The Settings page](docs/settings.md): the zoom, the theme and code colours, the fonts and text size, every key the app answers to, and its version.
- [Releasing](docs/releasing.md): tagging a version, and what a release holds.
- [Where the app differs from ldo and ldo-go](docs/differences.md).

---

## Layout

```text
src/LibreDevOps.Ldo.Core             vendor-neutral rules: errors, HTTP, the rules for changes, runbooks
src/LibreDevOps.Ldo.MicrosoftCloud   sign-in, profiles, hunting and PIM for Microsoft's clouds
src/LibreDevOps.Ldo.Atlassian        profiles, sign-in and Jira for Atlassian Cloud
src/LibreDevOps.Ldo.Demo             a made-up tenant, for demo mode and the tests
src/LibreDevOps.Ldo.App              view models and commands, with no WPF in them
src/LibreDevOps.Ldo.Telemetry.Otlp   optional export of traces and metrics
src/LibreDevOps.Ldo.Desktop          the WPF app
tests/                               one test project for each, and the layering rules
external/                            Microsoft's KQL parser, built from its source (a submodule)
benchmarks/                          benchmarks, outside the solution
```

---

## The family

My SOC Shift (ldo-dotnet) is the desktop member of a set of tools that do the same work in different shapes:

| Tool | What it is |
|---|---|
| [ldo](https://github.com/libre-devops/ldo-cli) | The command line, in Python, and the reference the others follow. |
| [ldo-go](https://github.com/libre-devops/ldo-go-cli) | The same command line as one Go binary. |
| [LibreDevOpsHelpers](https://github.com/libre-devops/powershell-helpers) | The PowerShell module. |
| My SOC Shift (ldo-dotnet) | This app: the checks as runbooks, in a window. |

---

## Contributing and security

See [CONTRIBUTING.md](CONTRIBUTING.md), and [SECURITY.md](SECURITY.md) to report a
vulnerability privately. [PRIVACY.md](PRIVACY.md) says what the app keeps and sends: nothing
comes to us.

## Licence

MIT. See [LICENSE](LICENSE). The app includes Microsoft's KQL parser, Kusto.Language, built from
its source under the Apache License 2.0 and used only when it is turned on in Settings: see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
