# Privacy

My SOC Shift is this repository's app (ldo-dotnet), made by Libre DevOps. This page says what it
does with information, for the app from the Microsoft Store and the app from this repository's
releases alike.

## What comes to us

Nothing. There is no server of ours behind the app, and it has no analytics, advertising or
tracking. It never sends anything to Libre DevOps or to the people who make it.

## What the app reads

The app signs you in to your own organisation's services, as you, through the Azure CLI's
sign-in or an app registration your organisation makes, and reads from them only what a page or
a runbook you open asks for:

- Microsoft: Entra ID and Microsoft Graph, Defender XDR and Defender for Endpoint, Azure Resource
  Manager, Key Vault and Log Analytics.
- Atlassian Jira, and any other API your team names in the settings file.

What they return, such as incidents, devices, users, sign-ins and roles, is shown to you and
kept only as the next section says. The app changes something in those services only when you
ask it to, after showing you what it will send.

## What stays on your computer

- The settings file, your own runbooks and how you laid out the app, in your user profile (see
  [Where the files are](docs/profiles.md#where-the-files-are)).
- The last 30 runs of each runbook: when each started, how long it took, how many steps
  succeeded, and the first step that failed and why.
- Which account each profile signed in as. The tokens a sign-in gives are kept in the encrypted
  cache Microsoft's sign-in library keeps for the app, and a password or API token you give the
  app is kept in Windows Credential Manager. Neither is written to a file in the clear.
- A report of any failure the app did not expect, with tokens and passwords taken out. It is
  never sent anywhere: you choose whether to attach one to a bug report.

Removing the app from the Microsoft Store removes its folder and these files with it. The zip's
files stay until you delete them.

## Telemetry

None, unless your settings file names an OpenTelemetry collector. Then the app sends its traces
and measurements to that collector only, which you or your team run. See
[Telemetry](docs/telemetry.md).

## Changes and questions

This page changes with the app, and its history is in this repository. Ask a question in the
repository's issues, or report a security problem privately as [SECURITY.md](SECURITY.md) says.
