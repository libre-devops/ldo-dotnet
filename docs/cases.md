# Cases

The Cases page lists Defender XDR's cases: those Defender made for incidents, and those people
made themselves, with how each stands against its service levels. Choose one to see its tasks
and its activity. It reads them through Microsoft Graph's case management
(`GET /beta/security/caseManagement/cases`), which is still beta only, and never changes a case.
The CLI has no cases command yet: this page is the app's own, and the line above its title,
`$ ldo xdr cases`, is the name the command is to have.

## What it needs

- `CaseManagement.Read.All` on the Graph token. The Azure CLI's own sign-in cannot ask for it
  unless an admin has consented the delegated permission for the Azure CLI's app, so use a profile
  with an app registration of your own that has it.
- One of the Entra roles Global Reader, Security Reader, Security Operator or Security
  Administrator.
- A profile in the public cloud: Microsoft Graph has case management in its global service only,
  so a profile in the US Government or China cloud is told so before anything is sent.

## Reading them

**Load cases** reads every case the sign-in can see, the latest changed first. Each shows its
kind (the incident's number, or **Manual** for one a person made), the incident's severity or the
case's priority, who has it, its status, and its worst service level:

- **Breached** and how long ago, in red: a service level missed and still open. The rail marks the
  page while there is one.
- **At risk** and how long is left, in amber.
- **On track** and how long is left.
- **Met**, **Completed, breached** or **Paused** once it no longer counts down.

A case's status is one of the tenant's own, as set up in Defender, so the page shows it as it is.
Above them, how many came from incidents and how many people made, and how many service levels
are breached or at risk. The chips narrow them to those breached or at risk, those nobody has,
those from incidents or those people made, and words typed narrow them further, matching a case's
name, status, kind, people, ID and what it is about.

## One case

Choose a case to see what it is about, its ID, status, severity or priority, who has it, when it
is due, and for an incident's case its alerts, the assets it touches and the verdict once one is
given. Under them, each service level it is held to, worst first.

Its tasks and activity are read when it is chosen, side by side:

- **Tasks**, those still to do first, by when they are due: each with its status, the kind of work
  (triage, contain, investigate, remediate, prevent), its priority, who has it and when it is due.
- **Activity**, the newest first: comments, and the audit log's record of what was done.

**Copy ID** puts the case's ID on the clipboard. **Open in Defender** opens an incident's case in
the Defender portal, at the address Graph gives; only an HTTPS address is opened.
