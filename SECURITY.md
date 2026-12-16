# Security Policy

## Supported Versions

Only `main` receives security updates. `ldo-dotnet` is an experiment at an early stage and has
no release yet: fixes land on `main`.

## Scope

`ldo-dotnet` is a desktop app for Windows that runs on your own machine. It is being built to
get access tokens from the Azure CLI or from a person's own sign-in, and to call Microsoft
Graph, Defender XDR and Azure Resource Manager as that person. It reads, apart from the few
actions that change a tenant, and those show a plan and wait for a confirmation before they
send anything. There is no server, no hosted service and no telemetry.

Much of that is still to be written. What is here today is in scope, and each part below
comes into scope as it lands.

In scope:

- Token handling: any path by which an access token could be shown, written to disk, logged,
  put on a trace, or sent to a host other than the API it was issued for.
- The HTTP rules (`src/LibreDevOps.Ldo.Core/Http`): any way for a request that changes
  something to be sent twice, for a redirect or a next link to carry a token to another host,
  or for TLS verification to be skipped.
- Actions that change a tenant: any way for one to send anything before its plan is
  confirmed, to change more than the plan showed, or to act for anyone but whoever is signed
  in.
- KQL (`src/LibreDevOps.Ldo.MicrosoftCloud/Kql`): any way for text in the editor to do
  anything but be sent, as a query, to the hunting API of the signed-in tenant.
- Settings and kept sign-ins: any way for the files to be created readable by other accounts,
  or for one profile's sign-in to be used for another tenant or cloud.
- Demo mode: any way for it to reach the network, a real sign-in or the real settings.
- The workflows in `.github/workflows/`, including their permissions.

Out of scope:

- What your own account is allowed to read or change. The app uses your permissions and
  cannot grant more.
- Vulnerabilities in the Azure CLI, .NET, Windows or the services themselves. Report those to
  their owners, for Microsoft through the
  [Microsoft Security Response Center](https://msrc.microsoft.com/report).
- Vulnerabilities in dependencies that already carry a public advisory: the build fails on
  those (NuGet's audit runs on every restore) and Dependabot tracks them.

## Reporting a Vulnerability

Report privately using GitHub's private vulnerability reporting:

**https://github.com/libre-devops/ldo-dotnet/security/advisories/new**

Do **not** open a public issue for an undisclosed vulnerability, and never include a real
access token, tenant id or host name in a report. Use placeholders.

Please include the affected component and commit, reproduction steps, the impact you believe
it has, and any suggested remediation.

## What to Expect

- Acknowledgement of receipt within **3 business days**.
- An initial triage decision within **7 business days**.

If the report is accepted, we will develop a fix and coordinate disclosure timing with you
once a patch is released. If it is declined, we will tell you why. This is a
volunteer-maintained experiment, so please be reasonable about timelines.
