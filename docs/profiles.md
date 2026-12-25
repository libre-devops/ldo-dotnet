# Profiles

A profile is a Microsoft tenant the app signs in to. The settings file
(`%APPDATA%\ldo-dotnet\settings.json`, or `settings\settings.json` under `LDO_DOTNET_HOME`; the
Microsoft Store's app keeps it [in its own folder](#where-the-files-are)) holds them in the same
shape as the CLI's config:

```json
{
  "microsoft": {
    "default_profile": "prod",
    "profiles": {
      "prod": { "tenant_id": "11111111-2222-3333-4444-555555555555", "description": "Production" },
      "platform": {
        "tenant_id": "11111111-2222-3333-4444-555555555555",
        "subscription_id": "66666666-7777-8888-9999-000000000000"
      },
      "gov": { "tenant_id": "22222222-3333-4444-5555-666666666666", "cloud": "usgov" }
    }
  }
}
```

A profile takes `tenant_id`, and may take `auth` (`azure-cli`, the default, or `interactive`),
`cloud` (`public`, the default, `usgov` or `china`), `client_id`, `subscription_id`,
`description`, `keep_sign_in`, `workspace` and `vaults`. A key the app does not know is an error
that names it in full.

`workspace` is the Log Analytics (or Microsoft Sentinel) workspace the Hunting page offers to run
queries in: its Workspace ID, its resource id or its name, as the CLI takes it (see
[Hunting](hunting.md#in-a-log-analytics-workspace)). The CLI's older `workspace_id` is read too,
when `workspace` is not given. One that is none of a workspace's names is an error naming the
profile.

`vaults` is a list of the Key Vaults the team looks after, by name or address, which the Expiry
page reads (see [Expiry](expiry.md#the-vaults-read)). Each must be a vault in the profile's cloud,
or the file is refused with the profile and the vault named. The CLI has no such key: it is the
app's own.

## The first profile

With no settings file, the app opens on a welcome page with a form for a first profile: its
name, the tenant's id, how it signs in (the Azure CLI, or a browser with an app registration's
client id), a description, and a Jira site and email if the team records in Jira. The file it
would write is shown beside the form as it is filled in. "Write it and open" checks it with the
same reader the app opens with, so a problem is said before anything is written; writes it only
where there is no file (never over one); and opens the app on it. Then run the
[setup check](runbooks.md#the-setup-check) to see each part can be reached.

No secret goes in the file. The Jira token is asked for on the Jira page and kept by Windows.

## On your own tenant

`just run`, or the app started without `--demo`, opens on the settings file. It needs a Microsoft
profile to open on: with an Atlassian profile alone it stays on the welcome page.

1. Start the app and fill in the welcome page's form, or write the settings file yourself.
2. Sign in, one of the two ways below.
3. For Jira, give the API token on the Jira page (see [Jira](jira.md#the-profile-and-the-token)).
   It is checked as it is kept, and a token the site refuses is forgotten at once. The app takes
   no token from the environment.
4. Run the [setup check](runbooks.md#the-setup-check). It changes nothing, and each step that
   fails says what is missing.

Opening the app only reads. Nothing in a tenant or a Jira site changes until you choose a button
that says so, and confirm what it shows it will send.

### The Azure CLI's sign-in

`"auth": "azure-cli"`, the default, uses the sign-in of the `az` on Windows. **Sign in**, in the
header, runs `az login --tenant <tenant id>` for you: the Azure CLI opens your browser, you sign
in there, and the app checks the sign-in again. The app never sees your password, and never reads
the Azure CLI's own token store: it asks `az` for a token as it needs one. **Cancel**, beside it
while it waits, gives the sign-in up, and so do five minutes without an answer and closing the
app; each way the `az` it started is ended. As when you run the command yourself, the Azure CLI's
default subscription may become one of that tenant's.

Signing in from a Windows terminal with the same command works as well: select the profile in the
header to have the sign-in checked again. An `az` inside WSL is another program with a sign-in of
its own, which the app never sees.

For that one run the app sets three of the Azure CLI's settings, and none that the Azure CLI
keeps: the sign-in is in the browser (Windows' own account picker needs a window to sit over, and
the run has none), nothing is asked about subscriptions, and what it prints has no colour codes.
What the Azure CLI prints is never shown, since it can name accounts: only Entra's error code is
taken from it, so a sign-in that fails says "Azure CLI sign-in to tenant ... failed (AADSTS50076)"
and how to see the Azure CLI's own message.

It is the quick way in, and it reaches what Microsoft lets the Azure CLI's own app ask for:

- Azure: PIM for Azure roles, Defender for Cloud, a workspace's queries, Key Vault.
- Defender for Endpoint, through your Defender role: Devices, Alerts, Indicators.
- The directory: Users and their sign-ins, a device in Entra, Expiry's app registrations.

It does not carry the Graph permissions behind Incidents, Hunting in Defender XDR (with Pivot,
Timeline and the device checks' antivirus versions), Conditional Access, Intune, or PIM for Entra
roles and for Groups; nor Detections and Cases, unless an admin has consented them for the Azure
CLI's app. Those say what they were refused for, and the rest still work. Signing in again doesn't
add a permission the Azure CLI's own app isn't given: use a profile with browser sign-in. A
runbook's page names the steps that can't run before a run (see
[What a profile's sign-in reaches](runbooks.md#what-a-profiles-sign-in-reaches)).

Some services give the Azure CLI a token only once you have signed in for that service on its own:
the Azure CLI then says to run `az login --scope` for it, as it may for Defender for Endpoint's
API (`https://api.securitycenter.microsoft.com/.default`). The app finds such a service as a page
reads it, or as a runbook's Sign in step starts a run, and **Sign in** then runs
`az login --tenant <tenant id> --scope <service>/.default` for you, one service at a time, until
each is signed in. The scope is only ever a service's own address followed by `/.default`.

### A browser sign-in, with an app registration

`"auth": "interactive"` signs in in your browser as an app registration of your own, named by
the profile's `client_id`. It reaches everything the registration has been given:

1. In the Entra admin centre, under App registrations, make a new registration for this tenant
   only.
2. Under Authentication, add the platform **Mobile and desktop applications** with the redirect
   URI `http://localhost`, and set **Allow public client flows** to Yes. It takes no client
   secret: the app signs in as you and never holds one.
3. Under API permissions, add the delegated permissions below, then grant admin consent.
4. Put its Application (client) ID in the profile:

```json
{ "tenant_id": "11111111-2222-3333-4444-555555555555", "auth": "interactive",
  "client_id": "33333333-4444-5555-6666-777777777777" }
```

Every permission is delegated, so it can do no more than you can: your own roles in Entra,
Defender and Azure still decide what you see. Leave out what you will not use; a page that lacks
one says which.

| API | Delegated permission | What uses it |
|---|---|---|
| Microsoft Graph | `SecurityIncident.Read.All` | Incidents (`SecurityIncident.ReadWrite.All` to change them) |
| Microsoft Graph | `SecurityAlert.Read.All` | A runbook's `alerts` step with `source` `all` |
| Microsoft Graph | `ThreatHunting.Read.All` | Hunting in Defender XDR, Pivot, Timeline, the device checks' antivirus versions |
| Microsoft Graph | `CustomDetection.Read.All` | Detections |
| Microsoft Graph | `CaseManagement.Read.All` | Cases |
| Microsoft Graph | `Policy.Read.All` | Conditional Access |
| Microsoft Graph | `User.Read.All`, `GroupMember.Read.All`, `Directory.Read.All`, `AuditLog.Read.All` | Users, and the names in a Conditional Access policy |
| Microsoft Graph | `Device.Read.All`, `DeviceManagementManagedDevices.Read.All` | Devices: a device in Entra, and in Intune |
| Microsoft Graph | `Application.Read.All` | Expiry, and the apps named in a Conditional Access policy |
| Microsoft Graph | `RoleManagement.Read.Directory`, `RoleAssignmentSchedule.ReadWrite.Directory` | PIM for Entra roles: reading them, and activating or approving |
| Microsoft Graph | `PrivilegedEligibilitySchedule.Read.AzureADGroup`, `PrivilegedAssignmentSchedule.ReadWrite.AzureADGroup`, `RoleManagementPolicy.Read.AzureADGroup` | PIM for Groups: reading them and their policies, and activating or approving |
| WindowsDefenderATP | `Machine.Read`, `Alert.Read`, `Vulnerability.Read`, `Ti.ReadWrite` | Devices, Alerts, a device's vulnerabilities, Indicators (Defender has no delegated permission that only reads them) |
| Azure Service Management | `user_impersonation` | PIM for Azure roles, Defender for Cloud, finding a workspace |
| Log Analytics API | `Data.Read` | Hunting in a workspace, Stale tables |
| Azure Key Vault | `user_impersonation` | Expiry, for the profile's `vaults` |

Each page's own guide says what it needs in full, with the roles and licences that go with it.

### Making it with Terraform

[`deploy/app-registration`](../deploy/app-registration/README.md) makes the same registration with
Terraform: the redirect, no secret, every read permission above with admin consent for every user,
and the write ones too when `write_permissions` is on. Its README says how, and what to put in the
profile afterwards.

### Adding a browser sign-in later

A profile that signs in through the Azure CLI can't reach Incidents, Cases, Detections, Hunting in
Defender XDR (with Pivot, Timeline and the device checks' antivirus versions), Conditional Access,
Intune, or PIM for Entra roles and groups: those pages say "Open a profile with browser sign-in".
Signing in to the Azure CLI again, with `az login --scope`, doesn't help: the Azure CLI signs in as
Microsoft's own app, and Entra gives it only the Graph permissions Microsoft has given that app
(or an admin has consented for it), refusing the rest (AADSTS65002). To add a browser sign-in
beside the one you have:

1. Make the app registration, once for the tenant: with
   [Terraform](../deploy/app-registration/README.md), or by hand as
   [above](#a-browser-sign-in-with-an-app-registration). It holds no secret, and signs in as you.
2. On the Settings page, under **Profiles**, choose **Add a profile**. It opens with a browser
   sign-in on the tenant of the profile that's open, named `browser`: paste the registration's
   Application (client) ID and choose **Add and reload**. The form adds the profile after the
   last one and leaves the rest of the settings file as it is (comments too), checks it with the
   same reader the app opens with, then reloads the settings, staying on the profile and page you
   were on. It says what's wrong instead when the file wouldn't be read with the profile in it.
3. Switch to the new profile with Ctrl+P or the profile button at the top right (see
   [Switching](#switching)). Its first page that needs Microsoft opens your browser to sign in,
   and the sign-in is kept after that.

Or add the profile yourself: open the settings file (the Settings page shows where it is, under
About), add a second profile beside the first with `"auth": "interactive"` and the client ID,
save it, and choose **Reload** when the status bar says "The settings file has changed.":

```json
{
  "microsoft": {
    "default_profile": "cli",
    "profiles": {
      "cli": { "tenant_id": "11111111-2222-3333-4444-555555555555" },
      "browser": {
        "tenant_id": "11111111-2222-3333-4444-555555555555",
        "auth": "interactive",
        "client_id": "33333333-4444-5555-6666-777777777777",
        "description": "Browser sign-in"
      }
    }
  }
}
```

To open on the browser sign-in each time, make it `default_profile` in the file.

## Switching

The app opens on `default_profile`, or on the first profile when none is named. The profile
button at the top right, or Ctrl+P, lists every profile: its name, how it signs in, what it
points at (the subscription when it is pinned to one, else the tenant, and the cloud when it is
not the public one) and its description. Type to filter by any of those, then Enter or a click
to switch. The command palette (Ctrl+K) has a "Switch to" line for each other profile too.

A switch brings that profile's own pages: its runbooks, Hunting and PIM. The first switch to a
profile makes them; a switch back shows them as they were left, then looks at the sign-in and
reads the roles again. Jira and Diagnostics are the app's own, so they stay the same across
profiles.

A switch is refused while a runbook is running or a PIM request is open, and the picker says
which: stop the run or let it finish, or send or close the request, then switch. Nothing goes on
unseen behind another profile.

The demo has two profiles on the same made-up tenant, so the switch can be tried there.

## Reading the file again

After changing the settings file, **Reload settings** (on the welcome page, on the Team runbooks
page shown when the runbooks could not be used, and in the command palette) opens the app on the
file as it is now, on the profile you were on when the file still has it, without closing the
window. A browser sign-in is kept, so nobody is asked to sign in again. It is refused, with the
reason in the status bar, while a runbook runs or a PIM request is open.

The app watches the file while it runs. When what it holds changes, the status bar says "The
settings file has changed." with **Reload**, on whichever profile is open, until it is read or put
back as it was. A save that changes nothing is not told, nor is the file the welcome page's form
writes, which the app opens on at once. It is never read by itself: a reload opens fresh pages.
When you read it, the app opens on the page you were on, and a hunt you were typing is carried
over; anything else part done on a page (a PIM request not yet sent) is not.

## Where the files are

| The app | The settings file, your own runbooks and the rail | What stays on this computer: sign-ins, runs, crash reports |
| --- | --- | --- |
| From the zip | `%APPDATA%\ldo-dotnet` | `%LOCALAPPDATA%\ldo-dotnet` |
| From the Microsoft Store | `%LOCALAPPDATA%\Packages\<the app's package>\LocalCache\Roaming\ldo-dotnet` | `%LOCALAPPDATA%\Packages\<the app's package>\LocalCache\Local\ldo-dotnet` |
| With `LDO_DOTNET_HOME` set | `settings` under it | `local` under it |

Windows gives an app from a package its own copy of the AppData folders: a new file goes there,
while a file already in the real folder is changed in place. So that nothing is split between the
two, the Store's app goes to its package's own folder itself, and the welcome page and the Settings
page show the settings file's real path.

- **From the zip to the Store's app:** start the Store's app once, then copy the files from
  `%APPDATA%\ldo-dotnet` into the folder its welcome page names, and **Reload settings**.
- **Removing the Store's app** removes its folder, and the files in it with it. Keep a copy of a
  settings file you made there.
