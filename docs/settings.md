# The Settings page

The last page in the rail, in every profile's frame and on the welcome page too. It holds what
is the person's own rather than the team's: the team's settings (the profiles, the runbooks,
Jira, the APIs) stay in `settings.json`, which a team can share. This page writes to that file
only when you add a profile, and then only adds it.

## Profiles

The profiles in the settings file, each with how it signs in and its description, and which is
open now. **Add a profile** opens a form for another one: its name, tenant, sign-in (a browser
sign-in, with an app registration's client ID, or the Azure CLI) and description, with the
profile as it will go into the file beside them. It opens as a browser sign-in on the open
profile's tenant, named `browser` (or `browser-2` and on, where that's taken), because that's
what the pages an Azure CLI sign-in can't reach need: see
[Adding a browser sign-in later](profiles.md#adding-a-browser-sign-in-later).

**Add and reload** adds the profile after the last one under `microsoft.profiles`, leaving every
other part of the file as it was, comments included. It reads the result with the same reader
the app opens with first, so a name that's taken, a tenant or client ID that isn't a GUID, or a
browser sign-in with no client ID is said and the file is left alone. Then it reloads the
settings, staying on the profile and page you were on; if a run or a PIM request stops the
reload, the profile is kept and the form says so. Esc or **Cancel** closes the form. The part
isn't shown in the demo, or on the welcome page, whose own form writes the first profile.

## Zoom

Everything in the window, text, icons and the rail, is drawn from 80% to 200% of its actual
size, in steps of 10. The window is laid out again at the new size, so text reflows rather
than being cut off, and a page that no longer fits scrolls.

| Keys | What they do |
| --- | --- |
| Ctrl and `=` (or the keypad's `+`) | Zoom in |
| Ctrl and `-` (or the keypad's `-`) | Zoom out |
| Ctrl and `0` | Back to the actual size |

The zoom is shared by every profile and kept for the next start, in `look.json` in the app's
local folder (beside the sign-in records and the runs). A `look.json` that cannot be read is
the actual size, and one that cannot be written is not kept; neither stops the app. The demo
reads and writes nothing, so its zoom lasts as long as it does.

## Theme

| Theme | What it is |
| --- | --- |
| As Windows | Light or dark as Windows is set for apps (Personalisation, Colours), followed as it changes. The first choice. |
| Light | Dark words on a light ground. |
| Dark | Light words on a dark ground: the app's first look. |

A change shows at once, the title bar included. While one of Windows' contrast themes is on
(Accessibility, Contrast themes), the app is drawn in that theme's colours whatever is chosen,
and the choices wait until it is off.

The app's few movements (a button easing to its hover colour, a page fading in, a dot breathing
while a sign-in is checked) follow Windows' own setting (Accessibility, Visual effects, Animation
effects): with it off, or over Remote Desktop, nothing moves and everything is drawn at once.

## Times

| Times | What it is |
| --- | --- |
| As Windows | This computer's time zone, as Windows is set (Time and language, Date and time), named under the choice. The first choice. |
| UTC | Always UTC, as many teams that work across time zones prefer. |

The pages (Jira's and Diagnostics' too), a runbook's step tables and a hunt's results show their
times in the one chosen, step tables and hunts to the second (`2026-12-16 08:52:13`). A change
applies at once to a runbook's tables; a page shows it from its next read. A PIM step's end time
says UTC after it, so it is never in doubt. What leaves the app keeps the time as the
service gave it, in UTC with its `Z`: a runbook's report, a table copied or saved as CSV, a value
a hunt's filter takes, and what is sent to Jira. The day a Jira record, a raised issue's summary
and Hunting's Add Jira comment are dated is today in the zone chosen. A scheduled runbook's time
and days are always this computer's, since they are when your shift starts. The demo starts on As
Windows and keeps nothing.

## Code colours

How KQL and the builder's code are coloured, in either theme: the app's own, Soft (quieter),
Colour-blind safe (Okabe and Ito's colours, told apart with any common colour blindness), or
Plain (one colour). Each is shown on a line of KQL as it is chosen, and comments are in italics
in all of them.

Every colour the app draws with, in both themes and with every set of code colours, meets WCAG
2.2's AA contrast (4.5 to 1 for words, 3 to 1 for a control's edge), and tests keep it so.

## Fonts and text size

| Setting | What it does |
| --- | --- |
| Text font | The font words are set in: the app's own (Segoe UI Variable), then those of the fonts made for reading on a screen (Segoe UI, Verdana, Sitka Text, Calibri, Tahoma, Arial) that the computer has. Each is shown in its own face. |
| Code font | The font KQL, ids and other code are set in: the app's own (Cascadia Mono), then those of the fixed-width fonts (Cascadia Code, Consolas, Lucida Console, Courier New) that the computer has. |
| Text size | How large words are drawn, from 90% to 200%, in steps of a tenth with minus and plus. Until you choose, it follows Windows' own text size (Settings, Accessibility, Text size), which Windows' own apps follow; As Windows follows it again. |

Text size makes the words larger and lets the pages reflow around them, where Zoom makes
everything larger, pictures and spacing too. Use whichever reads better, or both.

A font kept that the computer no longer has is the app's own again.

The theme, the times, the code colours, the fonts and the text size are kept with the zoom, in
`look.json`.

## Checking KQL

**Validate queries with Microsoft's KQL parser** has the Hunting page check each query with
Kusto.Language, Microsoft's own parser, in place of the app's lighter checks: see
[Hunting](hunting.md#with-microsofts-parser) for what it finds. It is off until you turn it on.
Beside the switch the page says whose code it is (Microsoft's, built into the app from its open
source under the Apache License 2.0, not from its NuGet package, which comes under other terms),
that turning it on accepts that licence, and that it runs in the app and sends nothing. **Show its
licence** shows the licence that ships beside the app.

The choice is yours, so it is kept where the settings are, in `kql-parser.json`, not in
`settings.json`. The demo keeps it for as long as it is open.

## APIs

The APIs a runbook's HTTP request steps read (see [HTTP requests](runbooks.md#http-requests)), such
as a team's CMDB, are named in `settings.json` under `apis`, each by an id:

```json
{
  "apis": {
    "cmdb": { "name": "CMDB", "base_url": "https://cmdb.contoso.example/api/",
              "auth": "basic", "user": "svc-ldo" },
    "changes": { "name": "Change calendar", "base_url": "https://changes.contoso.example/v2/",
                 "auth": "bearer" },
    "status": { "name": "Status page", "base_url": "https://status.contoso.example/",
                "auth": "none" }
  }
}
```

| key | what it is |
| --- | --- |
| the id | Letters, digits, dots, hyphens and underscores, starting with a letter or digit: what a step's `api` names. |
| `name` | Optional: the API's name as the pages show it, up to 64 characters (the id when not given). |
| `base_url` | Where every request goes: an `https` address with a host, and no user name, password, query or fragment, nor a `.` or `..` in its path. A step's path goes after it, so it is the same however the path is written. |
| `auth` | Required. `basic`: Basic, with `user` and a password; `bearer`: a bearer token; `none`: nothing. |
| `user` | The user name for `basic`, with no colon, up to 64 characters; left out for the others. |

A file with an `apis` table that can't be used says so on this page, naming the key and what it
must be; the profiles and runbooks still open, and a step that names an API not read fails when it
runs, saying so.

A password or token is never in `settings.json`, which a team shares: it is yours, set here and
kept in Windows Credential Manager. Under **APIs** this page lists each API with its base URL, how
it is signed in to and whether its password or token is set. **Set password...** or **Set
token...** opens a box to type it in, and **Save** stores it: the box is emptied at once, and what
was typed is never shown again, logged, traced or put in a message. **Remove password** or
**Remove token** deletes it. It is sent only in requests to the API's base URL, never to an address
a redirect names. The page reads Credential Manager only once the app has started, and the setup
check says when an API's password or token isn't set.

Only Basic and bearer tokens are supported. An API key in a header of its own (such as
`X-API-Key`) isn't supported yet, and nothing puts a secret in a query: a step's query parameter
named as a secret is refused. The demo names a made-up CMDB, with its password in memory only.

## Keys

Every key the app answers to: those that work everywhere, and beside them the hunting page's
and the PIM page's, which work only on their own page.

## About

The app's version and the commit it was built from, the .NET it runs on and the operating
system, with a button that copies them for a bug report, and where the settings file is. On your
own tenant, **Open the demo** opens the demo beside it, in a second window on the made-up tenant,
which sends no requests.

The status bar says which build is running: `dev` and the short commit for a build between
releases, and the version alone for a release. A build is a release only when it is made from its
own tag (`v` and the version in `Directory.Build.props`), as the release workflow makes it.
