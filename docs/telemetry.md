# Telemetry

The app sends nothing anywhere unless the settings file names an OpenTelemetry collector. With
one named, it sends its spans and measurements there over OTLP (HTTP and protobuf), from once
the window is drawn until it closes. The demo never sends anything.

```json
{
  "telemetry": {
    "otlp": "http://localhost:4318"
  }
}
```

The address is the collector's, as `OTEL_EXPORTER_OTLP_ENDPOINT` gives one: the app adds
`/v1/traces` and `/v1/metrics` to it. It must be `https`, or `http` to this computer only (`localhost`, `127.0.0.1` or
`[::1]`), since spans over `http` go in the clear. It may not hold a name, a password or a query:
the settings file never holds a secret. An address the app cannot use stops it opening, and the
welcome page says why, so that sending nothing never looks like sending.

A collector on this computer will do, such as Jaeger in a container, which takes OTLP over HTTP
on port 4318 and shows the traces on port 16686:

```sh
podman run --rm -p 16686:16686 -p 4318:4318 docker.io/jaegertracing/all-in-one
```

The app sends traces and measurements only, not logs: it writes no log records, to a collector
or to a file. What it did is on its spans, the requests it sent are on the
[diagnostics page](#the-diagnostics-page), and a failure nothing caught leaves a
[crash report](#crash-reports).

## What a span holds

| Span | Where it starts | Says |
| --- | --- | --- |
| A request, named by its method and route template (`GET /v1.0/roleManagement/...`) | `ApiClient.AttemptAsync` | the service, the host and port, the status, the resend count, whether it is sent once only |
| A page's command: `sign-in check`, `sign in`, `sign out`, `hunt run`, `pim refresh`, `pim review`, `pim send`, `jira check`, `jira token`, `jira look up` | the view model's command, such as `PimPageViewModel.RefreshAsync` | a trace of its own, so each request says which button it came from |
| A runbook run, named by the runbook's id; a step run on its own from the builder (Run step, Preview step) is named `try.`, the runbook's id, `.` and the step's id, and its two steps `sign-in` and `step` | `RunbookRunner.RunAsync` | a trace of its own; `ldo.preview` when it is a preview |
| A step, named by the step's id | `RunbookRunner.RunOneAsync` | how it ended: `succeeded`, `failed`, `cancelled`, `skipped` for a manual check you skipped, or `planned` for a change a preview didn't send; `ldo.preview` in a preview. A manual check's span covers the wait for your answer, never what you wrote |
| A run of confirmed changes (`send changes`) | `ChangeRunner.RunAsync` | linked to the span the plan was read in: a trace of its own when a click starts it, or under the runbook step that sends it; how the run ended |
| A change sent (`send change`) | `ChangeRunner.SendAsync` | how it ended: `changed`, `waiting_for_approval`, `accepted_answer_unread` or `failed` |

Every span also says the code that started it (`code.function.name`, `code.file.path` from the
repository's root, `code.line.number`), so searching the repository for its function finds it.
A failure says the error's class (`error.type`) and, for one of the app's own errors, its code
(such as `step.jira.refused`) as the status, never the error's text. The service is described
as `ldo-dotnet` and its version, never the computer's name or yours.

## What is measured

| Measurement | Unit | By |
| --- | --- | --- |
| `http.client.request.duration`: each attempt at a request | seconds | the service, the method, the host, the status, and the failure (`error.type`: the status from 400, `timeout`, or why there was no answer) |
| `ldo.runbook.step.duration`: each runbook step | seconds | how it ended (`ldo.outcome`), and `ldo.preview` for a preview's steps |
| `ldo.changes.sent`: each change sent | changes | how it ended (`ldo.outcome`) |

Measurements carry only the tags spans may, and are recorded in one place, `CoreMetrics`.

## The diagnostics page

The last page in the list shows every request the app has sent since it opened, newest first,
from memory only: the last 200, gone when the app closes. The one chosen shows its whole
address, its status, which attempt it was, how long it waited for its turn under the service's
limits (see [requests](differences.md#requests)), the service's request id, how it was reached (each
span from the runbook down, with the method, file and line that started it) and what was sent,
to 16 KB. None of that is on a span's tags: it rides on the span as a property no exporter
reads. "Copy as curl" gives a command for a POSIX shell that reads the token from `TOKEN`, and a
Jira account from `EMAIL`; the token itself is never shown or copied.

The status bar counts every request since the app opened and how many failed (a status from
400, or no answer); a click opens the Diagnostics page. A failure you have not looked at yet puts
a red dot beside Diagnostics in the list of pages, which goes once the page has been on show.

## Crash reports

A failure nothing in the app caught is written to a text file in
`%LOCALAPPDATA%\ldo-dotnet\crashes` (or `local\crashes` under `LDO_DOTNET_HOME`, and
[elsewhere](profiles.md#where-the-files-are) for the Store's app), the last 20
kept: when it came, from where, which build on which Windows, and the error with its stack.
Anything shaped like a token, a password or a client secret is taken out first, although the
app never puts one in an error. A failure on the window's own thread leaves the app running, with
a note in the corner saying where the report is; more than three in ten seconds close it, as it
is then failing over and over. A failure anywhere else closes the app, as .NET does, and still
leaves its report. Nothing is sent anywhere: send the file with a report if you want it looked at.

## What is never sent

What never goes on a span or a measurement: a token or a key, a request's whole address (its path with ids, or
its query), a request's or an answer's body, a profile's or a role's name, a reason typed for a
change, and what a service said. Only the tags in `SpanTags.Allowed` can be written, by one file,
and a test checks that each span holds no others.
