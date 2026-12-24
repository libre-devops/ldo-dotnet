# Security Policy

## Supported Versions

Only the latest release and `main` receive security updates. My SOC Shift (`ldo-dotnet`) is an
experiment: fixes land on `main` and go out in the next release.

## Scope

My SOC Shift (`ldo-dotnet`) is a desktop app for Windows that runs on your own machine. It is being built to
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

## How the code is checked

Every push to `main`, every pull request and a weekly run go through free scanners, whose
findings land in the repository's code scanning:

- **CodeQL** for the C# and for the workflows.
- **gitleaks** over every commit, for secrets.
- **Trivy** for known vulnerabilities in the NuGet packages (each project's lock file) and in the
  app as published with its own .NET runtime, as the MSIX carries it, and for secrets and
  misconfiguration. A high or critical vulnerability with a fix fails the run.
- **zizmor** for the workflows and Dependabot's settings: every action is pinned to a commit,
  each job has only the permissions it needs, and no tool version floats.
- **OpenSSF Scorecard** for how the repository is kept. Its results stay in the repository.
- Restoring checks every package against the known advisories, and Dependabot offers updates a
  week after they are published, so one from a hijacked account is usually pulled first.

Trivy and zizmor are pinned release downloads checked against their published SHA-256 and their
build attestations, never their actions: Trivy's action had its tags hijacked in March 2026.

## Reporting a Vulnerability

Report privately using GitHub's private vulnerability reporting:

**https://github.com/libre-devops/my-soc-shift/security/advisories/new**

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
