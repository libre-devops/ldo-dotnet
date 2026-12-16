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

## What a span holds

| Span | Where it starts | Says |
| --- | --- | --- |
| A request, named by its method and route template (`GET /v1.0/roleManagement/...`) | `ApiClient.AttemptAsync` | the service, the host and port, the status, the resend count, whether it is sent once only |
| A runbook run, named by the runbook's id | `RunbookRunner.RunAsync` | a trace of its own |
| A step, named by the step's id | `RunbookRunner.RunOneAsync` | how it ended: `succeeded`, `failed` or `cancelled` |
| A run of confirmed changes (`send changes`) | `ChangeRunner.RunAsync` | a trace of its own, linked to the span the plan was read in; how the run ended |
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
| `ldo.runbook.step.duration`: each runbook step | seconds | how it ended (`ldo.outcome`) |
| `ldo.changes.sent`: each change sent | changes | how it ended (`ldo.outcome`) |

Measurements carry only the tags spans may, and are recorded in one place, `CoreMetrics`.

## What is never sent

What never goes on a span or a measurement: a token or a key, a request's whole address (its path with ids, or
its query), a request's or an answer's body, a profile's or a role's name, a reason typed for a
change, and what a service said. Only the tags in `SpanTags.Allowed` can be written, by one file,
and a test checks that each span holds no others.
