# Hunting

The Hunting page is a KQL editor for Defender's advanced hunting and for Log Analytics (and
Microsoft Sentinel) workspaces. In Defender XDR it sends the query to Microsoft Graph
(`POST /v1.0/security/runHuntingQuery`), which needs `ThreatHunting.Read.All`; in a workspace,
to the Log Analytics query API (see [In a Log Analytics workspace](#in-a-log-analytics-workspace)).
Either way it shows what came back as a table. A query only reads: nothing in a tenant changes.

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

### With Microsoft's parser

Turn on **Validate queries with Microsoft's KQL parser** in Settings, and the query is checked as
you type by Kusto.Language, the parser behind Microsoft's own KQL editors, in place of the checks
above. Each problem it finds is `kql.kusto`, with its words and its own code (`KS142`) to look
it up by.

- **A mistake in the text** (an operator with nothing after it, a word where a value should be)
  is an error, underlined in red, and the query cannot be run.
- **In Defender XDR**, it also checks the tables, the columns and their types, and Defender's own
  functions (`AssignedIPAddresses`, `DeviceFromIP`, `FileProfile`, `SeenBy`), against the app's
  copy of Defender's tables. What it says about them is a warning, underlined in amber, and the
  query can still be run: Defender has the last word, and its tables may have moved on from the
  copy.
- **In a workspace**, only the text is checked: a workspace's tables are not the app's to know.

It is off until you turn it on. It is Microsoft's code under the Apache License 2.0, built into the
app from Microsoft's source (not its NuGet package), and it sends nothing: see
[THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).

## Opening a hunt

**Open query...** (Ctrl+O, or the command palette) lists, in this order:

- the team's own hunts, from the settings file's `hunts` table;
- every hunt step in the team's runbooks, marked with the runbook it belongs to;
- the queries from earlier in this session, newest first, with when each ran and what it gave
  (so many rows, failed or stopped). The last 30 are kept, and only while the app is open.

Typing narrows the list to the hunts holding every word, in the name, where it comes from, what
it is for or the query itself. Up and Down choose, Enter or a click opens, and Esc closes. Each of
the team's hunts is in the command palette too, as "Open hunt: name".

Opening a hunt replaces the query in the editor, and the last table goes with the query it
belonged to. A query you changed and had not run is not lost: it goes into the earlier list as
"not run" first.

A team's hunts are written like this, each under an id of lower-case letters, digits and
hyphens. The query is one string, or a list of lines, and `window` (`30d`, `7d`, `24h` or `1h`,
30 days when not given) says how far back it looks; opening the hunt chooses that window:

```json
{
  "hunts": {
    "risky-sign-ins": {
      "name": "Risky sign-ins",
      "purpose": "Sign-ins Entra rated high risk in the last day.",
      "window": "24h",
      "query": [
        "AADSignInEventsBeta",
        "| where Timestamp > ago(1d)",
        "| where RiskLevelDuringSignIn >= 100"
      ]
    }
  }
}
```

A hunts table that cannot be read is said at the top of the list, with the key it is about, and
the runbooks' hunts are still offered: it never stops the app opening.

## Running it

Run sends the query; Stop gives up waiting. A run that fails or is stopped leaves the last table
as it was and says why, and the rest of the app carries on.

Defender gives up on a query at three minutes, so the app waits four for an answer, where its
other requests have 30 seconds. A query with no answer by then fails saying so, and is not sent
again, because it may still be running: narrow the query or its time range, then run it again. A
query whose connection failed, or that found the service busy, is sent again as any read is.
Hunting queries are paced apart from the app's other requests to Microsoft Graph, four at once,
so a slow query never holds back the reads of roles, users or incidents.

## In a Log Analytics workspace

**Run in** under the page's title chooses where the query runs: **Defender XDR**, or a **Log
Analytics workspace**, which is how Microsoft Sentinel's tables (`SigninLogs`, `SecurityEvent`,
`AzureActivity` and the rest) are reached. Choosing a workspace shows a box for it, filled with
the profile's own `workspace` (see [Profiles](profiles.md)) when it has one. A workspace can be
named any of its three ways, as `ldo logs query --workspace` takes it:

- its **Workspace ID**, the GUID on its Overview page, which the query API wants and which needs
  nothing looked up;
- its **resource ID**, `/subscriptions/.../resourceGroups/.../providers/Microsoft.OperationalInsights/workspaces/NAME`,
  read from Resource Manager;
- its **name**, looked for with Resource Graph in every subscription you can read. A name used by
  more than one workspace is refused, naming each, so you can give the one you mean.

A resource id or a name is looked up once, the first time a query runs there. Querying a
workspace rests on Azure roles, not Graph permissions: Log Analytics Reader (or Reader, or a
Microsoft Sentinel role) on the workspace, and Reader to look one up by its resource id or name.
The token is asked for the query API (`https://api.loganalytics.io/.default`, or its US Government
or China address). The service gives up on a query at three minutes, so here too the app waits
four and does not send a query again when they pass. When it gives part of a
result, the table is kept and what it said is shown beside the count of rows. Queries are paced to
its published limits: 200 every 30 seconds, and five at once.

## How far back a hunt looks

The chips beside the editor's name (**30d**, **7d**, **24h**, **1h**) choose how far back a run
looks, counted back from now. The choice goes to Graph as the query's `Timespan` (`P7D`, `P1D`,
`PT1H`). 30 days is Graph's own default, so with **30d** chosen nothing extra is sent. A workspace
has no default of its own, so it is always sent the window, `P30D` included. If the query
has a time filter of its own as well (`where Timestamp > ago(1d)`), Graph applies the shorter of
the two. A team's hunt or a runbook's hunt step can give its own `window`, which is chosen when it
is opened; a query from earlier keeps the window it ran over.

## Reading the results

The table grows to the bottom of the page and then scrolls, and only the rows in view are drawn,
so a hunt that gives thousands of rows stays quick. Each column is as wide as its longest text
(within reason), and a table wider than the page scrolls sideways, headings and rows together. A
cell cut short shows in full when the pointer rests on it.

- Click a column's heading to sort by it, smallest first; click again to turn it round. A column
  whose every cell is a number sorts as numbers (9 before 41), anything else as text, case
  ignored. Times sort in order, since Defender writes them as `2026-12-16T08:44:00Z`.
- **Find in results** keeps the rows holding every word typed, each in any cell, case
  ignored, and says how many of how many are shown.

## Narrowing the query from a value

Right-click a value in the results to **show only rows with this value** or **leave out rows
with this value**. A `where` line is added at the end of the query, and the query runs again
(unless the checks find a problem in it, when the line is added and the run waits for you):

```kql
| where FileName == "certutil.exe"
| where Logons != 41
| where Timestamp == datetime(2026-12-16T08:44:00.0000000Z)
| where isnotempty(AccountName)
```

The line is at the end, so it filters what the query gives, whatever comes before it. The value
is written in its column's type, as the result's schema gives it: a number or a time only when it
reads as one, and anything else compared as text (`tostring(Column) == "..."`). Strings are
escaped as KQL's rules say (a backslash, a double quote, a tab and line breaks). A value holding
another control character, or a column whose name has a quote or a bracket in it, gets no line:
the menu item is greyed out rather than write something unsafe into the query. **Copy value**
puts the value on the clipboard.

Unlike the find box, which only hides rows already fetched, a line in the query asks the service
again, so it can find rows the first run left out.

## Recording results in Jira

With a Jira site in the settings, **Add Jira comment...** on the results card adds them to an issue
as a comment. The comment is shown before anything is sent, exactly as it will be added: a heading
with the day's date, how far back the hunt looked, the query as it ran (not as the editor holds it
now), how many rows it gave, and the first 20 rows as they are shown, sorted and found. Type the
issue's key (`SOC-1042`), then **Review**: the issue's comments are read first, and if one says
exactly this already nothing is sent. **Add comment** sends it once. A plan more than five
minutes old is read again rather than sent, and the profile cannot be switched while a record is
open. The next record starts with the issue the last one went to.

## Taking the results elsewhere

Copy and Save take the rows as they are shown: sorted, and narrowed by the find box.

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

## Making it a runbook step

A hunt worth running every shift belongs in a runbook. **Add to runbook**, beside Open a hunt,
shows the runbook builder with the query added as a hunt step at the end of the runbook being
built, with the window chosen here and, when it runs in a workspace, that workspace. A hunt opened
from the library and not changed comes with its name and description, and a runbook's hunt as its
step holds it, without the empty values declared here for what that runbook asks for at Run. Give
the step a name, say what it expects to find, and save ([Your own runbooks](runbooks.md#your-own-runbooks)).
The builder's hunt step can also be filled from the library itself, with **From library** on its card.
A runbook's hunt step goes the other way with **Open in Hunting** on the runbook's page.
