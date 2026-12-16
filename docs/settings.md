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

## Keys

Every key the app answers to: those that work everywhere, and beside them the hunting page's
and the PIM page's, which work only on their own page.

## About

The app's version and the commit it was built from, the .NET it runs on and the operating
system, with a button that copies them for a bug report, and where the settings file is.

The status bar says which build is running: `dev` and the short commit for a build between
releases, and the version alone for a release. A build is a release only when it is made from its
own tag (`v` and the version in `Directory.Build.props`), as the release workflow makes it.
