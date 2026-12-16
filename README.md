# ldo-dotnet

A desktop app for Microsoft cloud work, written in C# on .NET 10 with WPF. A click in the
window runs real .NET code in the same process, so it can be followed with .NET's own
debugger and diagnostics.

It is an experiment, and it is at its very start: the projects build and a first window
opens. The first feature will be Privileged Identity Management (PIM): seeing your roles,
and activating and deactivating them.

## Try it

You need the .NET 10 SDK and [just](https://github.com/casey/just). The app runs on Windows.
It builds on Linux too, which is how it is developed (in WSL, running on the Windows side).

```bash
just build         # build every project
just test          # the tests that run on Linux
just test-windows  # the WPF tests, on Windows, with no window shown
just run           # build the app and open its window
just check         # all of the checks
```

## Docs

- [Profiles](docs/profiles.md): the tenants the app signs in to, and switching between them.
- [PIM](docs/pim.md): the tabs, the filter and the area chips on the PIM page.
- [Runbooks](docs/runbooks.md): the day's checks, written in the settings file.
- [Telemetry](docs/telemetry.md): sending spans to an OpenTelemetry collector, and what they hold.
- [The Settings page](docs/settings.md): the zoom, every key the app answers to, and its version.
- [Releasing](docs/releasing.md): tagging a version, and what a release holds.
- [Where the app differs from ldo and ldo-go](docs/differences.md).

## Layout

```text
src/LibreDevOps.Ldo.Core             vendor-neutral rules: errors, HTTP, the rules for changes
src/LibreDevOps.Ldo.MicrosoftCloud   sign-in, profiles and PIM for Microsoft's clouds
src/LibreDevOps.Ldo.Atlassian        profiles, sign-in and Jira for Atlassian Cloud
src/LibreDevOps.Ldo.Demo             a made-up tenant, for demo mode and the tests
src/LibreDevOps.Ldo.App              view models and commands, with no WPF in them
src/LibreDevOps.Ldo.Telemetry.Otlp   optional export of traces
src/LibreDevOps.Ldo.Desktop          the WPF app
tests/                               one test project for each, and the layering rules
benchmarks/                          benchmarks, outside the solution
```

## Licence

MIT. See [LICENSE](LICENSE).
