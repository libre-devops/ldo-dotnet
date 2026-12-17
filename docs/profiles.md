# Profiles

A profile is a Microsoft tenant the app signs in to. The settings file
(`%APPDATA%\ldo-dotnet\settings.json`, or `settings\settings.json` under `LDO_DOTNET_HOME`)
holds them in the same shape as the CLI's config:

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

After changing the settings file, "Read the settings file again" (on the welcome page, on the
daily checks page when the runbooks could not be used, and in the command palette) opens the app
on the file as it is now, on the profile you were on when the file still has it, without closing
the window. A browser sign-in is kept, so nobody is asked to sign in again. It is refused, with
the reason in the status bar, while a runbook runs or a PIM request is open.

The app watches the file while it runs. When it changes, the status bar says so with "Read it
again", on whichever profile is open, until it is read. It is never read by itself: a reload
opens fresh pages. When you read it, the app opens on the page you were on, and a hunt you were
typing is carried over; anything else part done on a page (a PIM request not yet sent) is not.
