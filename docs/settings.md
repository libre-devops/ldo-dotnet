# The Settings page

The last page in the rail, in every profile's frame and on the welcome page too. It holds what
is the person's own rather than the team's: the team's settings (the profiles, the runbooks,
Jira) stay in `settings.json`, which a team can share; this page never writes to that file.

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

## Keys

Every key the app answers to: those that work everywhere, and beside them the hunting page's
and the PIM page's, which work only on their own page.

## About

The app's version and the commit it was built from, the .NET it runs on and the operating
system, with a button that copies them for a bug report, and where the settings file is.

The status bar says which build is running: `dev` and the short commit for a build between
releases, and the version alone for a release. A build is a release only when it is made from its
own tag (`v` and the version in `Directory.Build.props`), as the release workflow makes it.
