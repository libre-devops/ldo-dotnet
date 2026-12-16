# Hunting

The Hunting page is a KQL editor for Defender's advanced hunting. It sends the query to
Microsoft Graph (`POST /v1.0/security/runHuntingQuery`), which needs `ThreatHunting.Read.All`,
and shows what came back as a table. A query only reads: nothing in a tenant changes.

## Writing a query

The editor colours the query and checks its shape as you type, before anything is sent. A query
with a problem below cannot be run, because the service would only refuse it, more slowly:

| Code | What is wrong |
|---|---|
| `kql.empty` | The query is empty. |
| `kql.literal.open` | A string is never closed. |
| `kql.bracket.open` | A bracket is never closed. |
| `kql.bracket.stray` | A bracket closes nothing. |
| `kql.pipe.empty` | Nothing follows a pipe. |
| `kql.pipe.first` | The query starts with a pipe instead of a table. |

These check the shape only. A table or a column that does not exist is for the service to say,
and its answer is shown with a hint.

## Running it

Run sends the query; Stop gives up waiting. A run that fails or is stopped leaves the last table
as it was and says why, and the rest of the app carries on.

## Taking the results elsewhere

Once a run has rows:

- **Copy** puts them on the clipboard as tab-separated text with the column names first, which
  pastes as a table into a spreadsheet, a Jira comment or a chat. A tab or a line break inside a
  cell becomes a space.
- **Save as CSV...** asks where to save a CSV file, named for the time, such as
  `hunt-20261216-0930.csv`. It is UTF-8 with a byte order mark, so Excel reads names in any
  language, and follows RFC 4180: a cell holding a comma, a quote or a line break is quoted.

Hunt results hold text from the devices hunted: command lines, file names, URLs. Someone can put
`=HYPERLINK(...)` or `=cmd|...` in a file name, and a spreadsheet opening the CSV would read it
as a formula. So a cell that starts with `=`, `+`, `-`, `@`, a tab or a carriage return is saved
with a `'` in front, and a spreadsheet shows it as text. The clipboard copy is left as it was
found, since it usually goes into a ticket or a chat.
